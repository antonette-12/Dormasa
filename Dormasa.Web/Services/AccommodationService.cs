using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dormasa.Web.Services
{
    public class AccommodationService : IAccommodationService
    {
        private static readonly HashSet<string> AllowedHighlights = new(StringComparer.OrdinalIgnoreCase)
        {
            "Cleanliness",
            "Safety",
            "Location",
            "Value for money",
            "Landlord responsiveness",
            "Noise level"
        };

        private readonly ApplicationDbContext _db;

        public AccommodationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public static string FormatPublicReviewerName(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return "Verified Tenant";
            }

            string[] parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return $"{parts[0]} {char.ToUpperInvariant(parts[1][0])}.";
            }

            return parts[0];
        }

        public async Task<BrowseViewModel> GetBrowseDataAsync(BrowseViewModel filter, int? currentUserId = null)
        {
            filter ??= new BrowseViewModel();

            List<University> universities = await _db.Universities
                .OrderBy(u => u.Id)
                .ToListAsync();

            if (filter.UniversityId == null && string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                University? defaultCampus = universities.FirstOrDefault(u => u.ShortName == "PUP Sta. Mesa")
                    ?? universities.FirstOrDefault();

                if (defaultCampus != null)
                {
                    filter.UniversityId = defaultCampus.Id;
                }
            }

            IQueryable<Accommodation> query = _db.Accommodations
                .Include(a => a.University)
                .Include(a => a.Landlord)
                .Where(a => a.IsActive);

            if (filter.UniversityId.HasValue && filter.UniversityId.Value > 0)
            {
                query = query.Where(a => a.UniversityId == filter.UniversityId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                string term = filter.SearchQuery.Trim().ToLower();
                query = query.Where(a =>
                    a.Title.ToLower().Contains(term) ||
                    a.Address.ToLower().Contains(term) ||
                    (a.University != null && (
                        a.University.ShortName.ToLower().Contains(term) ||
                        a.University.Name.ToLower().Contains(term) ||
                        a.University.Area.ToLower().Contains(term))));
            }

            List<string> selectedTypes = filter.Types.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
            if (selectedTypes.Count > 0)
            {
                query = query.Where(a => selectedTypes.Contains(a.AccommodationType));
            }

            List<string> selectedDormTypes = filter.DormTypes.Where(d => !string.IsNullOrWhiteSpace(d)).ToList();
            if (selectedDormTypes.Count > 0)
            {
                query = query.Where(a => selectedDormTypes.Contains(a.DormType));
            }

            List<string> selectedRoomTypes = filter.RoomTypes.Where(r => !string.IsNullOrWhiteSpace(r)).ToList();
            if (selectedRoomTypes.Count > 0)
            {
                query = query.Where(a => selectedRoomTypes.Contains(a.RoomType));
            }

            if (filter.MinBudget.HasValue && filter.MinBudget.Value > 0)
            {
                query = query.Where(a => a.MonthlyRent >= filter.MinBudget.Value);
            }

            if (filter.MaxBudget.HasValue && filter.MaxBudget.Value > 0)
            {
                query = query.Where(a => a.MonthlyRent <= filter.MaxBudget.Value);
            }

            if (filter.MinRating.HasValue && filter.MinRating.Value > 0)
            {
                query = query.Where(a => a.AverageRating >= filter.MinRating.Value);
            }

            query = filter.SortBy switch
            {
                "PriceAsc" => query.OrderBy(a => a.MonthlyRent).ThenBy(a => a.Id),
                "PriceDesc" => query.OrderByDescending(a => a.MonthlyRent).ThenBy(a => a.Id),
                "RatingDesc" => query.OrderByDescending(a => a.AverageRating).ThenByDescending(a => a.ReviewCount),
                "Nearest" => query.OrderBy(a => a.DistanceMeters).ThenBy(a => a.Id),
                _ => query.OrderBy(a => a.Id)
            };

            List<Accommodation> results = await query.ToListAsync();

            var savedIds = new HashSet<int>();
            if (currentUserId.HasValue)
            {
                List<int> ids = await _db.SavedListings
                    .Where(s => s.UserId == currentUserId.Value)
                    .Select(s => s.AccommodationId)
                    .ToListAsync();
                savedIds = ids.ToHashSet();
            }

            string campusLabel = "all campuses";
            if (filter.UniversityId.HasValue && filter.UniversityId.Value > 0)
            {
                campusLabel = universities.FirstOrDefault(u => u.Id == filter.UniversityId.Value)?.ShortName ?? "campus";
            }
            else if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                campusLabel = filter.SearchQuery.Trim();
            }

            filter.Universities = universities;
            filter.Listings = results;
            filter.SavedAccommodationIds = savedIds;
            filter.ActiveCampusName = campusLabel;

            return filter;
        }

        public async Task<bool> ToggleSaveAsync(int userId, int accommodationId)
        {
            SavedListing? existing = await _db.SavedListings
                .FirstOrDefaultAsync(s => s.UserId == userId && s.AccommodationId == accommodationId);

            if (existing != null)
            {
                _db.SavedListings.Remove(existing);
                await _db.SaveChangesAsync();
                return false;
            }

            bool listingExists = await _db.Accommodations.AnyAsync(a => a.Id == accommodationId);
            if (!listingExists)
            {
                return false;
            }

            _db.SavedListings.Add(new SavedListing
            {
                UserId = userId,
                AccommodationId = accommodationId,
                SavedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<ListingDetailsViewModel?> GetListingDetailsAsync(
            int accommodationId,
            int? currentUserId = null,
            string reviewSort = "Newest")
        {
            Accommodation? listing = await _db.Accommodations
                .Include(a => a.University)
                .Include(a => a.Landlord)
                .Include(a => a.Reviews)
                .FirstOrDefaultAsync(a => a.Id == accommodationId && a.IsActive);

            if (listing == null)
            {
                return null;
            }

            IEnumerable<TenantReview> sortedReviews = reviewSort switch
            {
                "HighestRated" => listing.Reviews.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt),
                "LowestRated" => listing.Reviews.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAt),
                "MostHelpful" => listing.Reviews.OrderByDescending(r => r.HelpfulCount).ThenByDescending(r => r.CreatedAt),
                _ => listing.Reviews.OrderByDescending(r => r.CreatedAt)
            };

            List<string> amenities = (listing.AmenitiesCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            bool isSaved = false;
            bool hasPendingRequest = false;
            if (currentUserId.HasValue)
            {
                isSaved = await _db.SavedListings
                    .AnyAsync(s => s.UserId == currentUserId.Value && s.AccommodationId == accommodationId);

                hasPendingRequest = await _db.RentalRequests
                    .AnyAsync(r => r.StudentId == currentUserId.Value && r.AccommodationId == accommodationId && r.Status == "Pending");
            }

            return new ListingDetailsViewModel
            {
                Listing = listing,
                Amenities = amenities,
                Reviews = sortedReviews.ToList(),
                ReviewSort = reviewSort,
                StarCounts = ComputeStarBreakdown(listing.ReviewCount, listing.AverageRating, listing.Reviews.ToList()),
                IsSaved = isSaved,
                HasPendingRentRequest = hasPendingRequest,
                LandlordInitials = MessagingService.ComputeInitials(listing.Landlord?.FullName ?? "AR")
            };
        }

        public async Task<int?> MarkReviewHelpfulAsync(int reviewId)
        {
            TenantReview? review = await _db.TenantReviews.FirstOrDefaultAsync(r => r.Id == reviewId);
            if (review == null)
            {
                return null;
            }

            review.HelpfulCount += 1;
            await _db.SaveChangesAsync();
            return review.HelpfulCount;
        }

        public async Task<(bool Success, string Message)> SubmitRentalRequestAsync(int studentId, int accommodationId)
        {
            AppUser? student = await _db.Users.FirstOrDefaultAsync(u => u.Id == studentId);
            if (student == null)
            {
                return (false, "Account not found.");
            }

            if (!student.IsIdVerified)
            {
                return (false, "Please verify your ID before requesting to rent a property.");
            }

            Accommodation? listing = await _db.Accommodations
                .Include(a => a.Landlord)
                .FirstOrDefaultAsync(a => a.Id == accommodationId && a.IsActive);

            if (listing == null)
            {
                return (false, "Listing not found.");
            }

            if (listing.AvailableSlots <= 0)
            {
                return (false, "No slots are currently available for this listing.");
            }

            bool alreadyPending = await _db.RentalRequests
                .AnyAsync(r => r.StudentId == studentId && r.AccommodationId == accommodationId && r.Status == "Pending");

            if (alreadyPending)
            {
                return (true, "Your rental request is already pending with the landlord.");
            }

            _db.RentalRequests.Add(new RentalRequest
            {
                StudentId = studentId,
                AccommodationId = accommodationId,
                Status = "Pending",
                RequestedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            return (true, $"Rental request sent to {listing.Landlord?.FullName ?? "the landlord"}!");
        }

        public async Task<WriteReviewViewModel?> GetWriteReviewModelAsync(int accommodationId, int userId)
        {
            Accommodation? listing = await _db.Accommodations
                .Include(a => a.University)
                .FirstOrDefaultAsync(a => a.Id == accommodationId && a.IsActive);

            if (listing == null)
            {
                return null;
            }

            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);

            return new WriteReviewViewModel
            {
                AccommodationId = listing.Id,
                Listing = listing,
                Rating = 4,
                PublicReviewerName = FormatPublicReviewerName(user?.FullName ?? "Juan Dela Cruz"),
                StayPeriodRange = "Aug 2025 to Jun 2026"
            };
        }

        public async Task<(bool Success, string? ErrorMessage, TenantReview? Review)> AddReviewAsync(
            int userId,
            WriteReviewViewModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return (false, "User account not found.", null);
            }

            if (!user.IsIdVerified)
            {
                return (false, "Only ID-verified past tenants can leave a review.", null);
            }

            Accommodation? listing = await _db.Accommodations
                .FirstOrDefaultAsync(a => a.Id == model.AccommodationId && a.IsActive);

            if (listing == null)
            {
                return (false, "Listing not found.", null);
            }

            if (model.Rating < 1 || model.Rating > 5)
            {
                return (false, "Please select a star rating from 1 to 5.", null);
            }

            string trimmedComment = (model.Comment ?? string.Empty).Trim();
            if (trimmedComment.Length < 20 || trimmedComment.Length > 500)
            {
                return (false, "Please write at least 20 characters so your review helps others.", null);
            }

            List<string> validHighlights = (model.Highlights ?? new List<string>())
                .Where(h => !string.IsNullOrWhiteSpace(h) && AllowedHighlights.Contains(h.Trim()))
                .Select(h => h.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            string? highlightsCsv = validHighlights.Count > 0
                ? string.Join(", ", validHighlights)
                : null;

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                var review = new TenantReview
                {
                    AccommodationId = listing.Id,
                    ReviewerName = FormatPublicReviewerName(user.FullName),
                    StayPeriod = "Stayed Aug 2025 – Jun 2026",
                    ReviewMonthLabel = DateTime.Now.ToString("MMM yyyy"),
                    Rating = model.Rating,
                    HighlightsCsv = highlightsCsv,
                    Comment = trimmedComment,
                    HelpfulCount = 0,
                    CreatedAt = DateTime.UtcNow
                };

                _db.TenantReviews.Add(review);

                decimal totalPoints = (listing.AverageRating * listing.ReviewCount) + model.Rating;
                listing.ReviewCount += 1;
                listing.AverageRating = Math.Round(totalPoints / listing.ReviewCount, 1, MidpointRounding.AwayFromZero);

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                return (true, null, review);
            }
            catch
            {
                if (tx != null)
                {
                    await tx.RollbackAsync();
                }
                throw;
            }
            finally
            {
                if (tx != null)
                {
                    await tx.DisposeAsync();
                }
            }
        }

        public static Dictionary<int, int> ComputeStarBreakdown(
            int totalReviews,
            decimal averageRating,
            List<TenantReview> loadedReviews)
        {
            if (totalReviews <= 0)
            {
                return new Dictionary<int, int> { [5] = 0, [4] = 0, [3] = 0, [2] = 0, [1] = 0 };
            }

            if (loadedReviews.Count >= totalReviews)
            {
                return new Dictionary<int, int>
                {
                    [5] = loadedReviews.Count(r => r.Rating == 5),
                    [4] = loadedReviews.Count(r => r.Rating == 4),
                    [3] = loadedReviews.Count(r => r.Rating == 3),
                    [2] = loadedReviews.Count(r => r.Rating == 2),
                    [1] = loadedReviews.Count(r => r.Rating == 1)
                };
            }

            int maxPoints = totalReviews * 5;
            int targetPoints = Math.Clamp((int)Math.Round(totalReviews * averageRating), totalReviews, maxPoints);
            int deficit = maxPoints - targetPoints;

            int c1 = 0;
            int c2 = 0;
            if (averageRating < 4.2m && deficit >= 4)
            {
                c2 = Math.Min(totalReviews / 4, deficit / 3);
                deficit -= c2 * 3;
            }

            int c3 = Math.Min(totalReviews - c2, Math.Max(deficit / 5, Math.Max(0, deficit - (totalReviews - c2))));
            deficit -= c3 * 2;

            int c4 = Math.Clamp(deficit, 0, totalReviews - c2 - c3);
            int c5 = Math.Max(0, totalReviews - c4 - c3 - c2 - c1);

            return new Dictionary<int, int>
            {
                [5] = c5,
                [4] = c4,
                [3] = c3,
                [2] = c2,
                [1] = c1
            };
        }
    }
}