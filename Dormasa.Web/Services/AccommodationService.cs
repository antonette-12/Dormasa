using System.Globalization;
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

        private static readonly string[] StandardComparisonAmenities =
        {
            "Free Wi-Fi",
            "CCTV and guard",
            "Laundry area",
            "Study area",
            "Shared kitchen",
            "Water included",
            "Air conditioning",
            "Parking"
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

        public async Task<SavedPlacesViewModel> GetSavedPlacesAsync(
            int userId,
            string? statusFilter = "All",
            string? sortBy = "Recent")
        {
            string normalizedStatus = statusFilter?.Trim() switch
            {
                string s when s.Equals("Available", StringComparison.OrdinalIgnoreCase) => "Available",
                string s when s.Equals("Full", StringComparison.OrdinalIgnoreCase) => "Full",
                _ => "All"
            };

            string normalizedSort = string.IsNullOrWhiteSpace(sortBy) ? "Recent" : sortBy.Trim();

            List<SavedListing> savedRecords = await _db.SavedListings
                .Include(s => s.Accommodation)
                    .ThenInclude(a => a!.University)
                .Include(s => s.Accommodation)
                    .ThenInclude(a => a!.Landlord)
                .Where(s => s.UserId == userId && s.Accommodation != null && s.Accommodation.ListingStatus != "Draft")
                .ToListAsync();

            List<SavedPlaceCardViewModel> allCards = savedRecords.Select(s =>
            {
                Accommodation acc = s.Accommodation!;
                bool isAvail = acc.AvailableSlots > 0 && acc.ListingStatus != "Full";
                return new SavedPlaceCardViewModel
                {
                    Listing = acc,
                    SavedAt = s.SavedAt,
                    SavedDateLabel = s.SavedAt.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture),
                    IsAvailable = isAvail
                };
            }).ToList();

            int totalCount = allCards.Count;
            int availableCount = allCards.Count(c => c.IsAvailable);
            int fullCount = totalCount - availableCount;

            IEnumerable<SavedPlaceCardViewModel> filtered = normalizedStatus switch
            {
                "Available" => allCards.Where(c => c.IsAvailable),
                "Full" => allCards.Where(c => !c.IsAvailable),
                _ => allCards
            };

            filtered = normalizedSort switch
            {
                "PriceAsc" => filtered.OrderBy(c => c.Listing.MonthlyRent).ThenByDescending(c => c.SavedAt),
                "PriceDesc" => filtered.OrderByDescending(c => c.Listing.MonthlyRent).ThenByDescending(c => c.SavedAt),
                "RatingDesc" => filtered.OrderByDescending(c => c.Listing.AverageRating).ThenByDescending(c => c.Listing.ReviewCount),
                "Nearest" => filtered.OrderBy(c => c.Listing.DistanceMeters).ThenByDescending(c => c.SavedAt),
                _ => filtered.OrderByDescending(c => c.SavedAt).ThenBy(c => c.Listing.Id)
            };

            return new SavedPlacesViewModel
            {
                TotalSavedCount = totalCount,
                AvailableCount = availableCount,
                FullCount = fullCount,
                SelectedStatus = normalizedStatus,
                SortBy = normalizedSort,
                Items = filtered.ToList()
            };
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
                .FirstOrDefaultAsync(a => a.Id == accommodationId && a.ListingStatus != "Draft" && (a.IsActive || a.ListingStatus == "Full"));

            if (listing == null)
            {
                return null;
            }

            List<TenantReview> visibleReviews = listing.Reviews
                .Where(r => r.ModerationStatus != "Removed")
                .ToList();

            IEnumerable<TenantReview> sortedReviews = reviewSort switch
            {
                "HighestRated" => visibleReviews.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt),
                "LowestRated" => visibleReviews.OrderBy(r => r.Rating).ThenByDescending(r => r.CreatedAt),
                "MostHelpful" => visibleReviews.OrderByDescending(r => r.HelpfulCount).ThenByDescending(r => r.CreatedAt),
                _ => visibleReviews.OrderByDescending(r => r.CreatedAt)
            };

            List<string> amenities = (listing.AmenitiesCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            bool isSaved = false;
            bool isUserVerified = false;
            bool hasPendingRequest = false;
            bool hasApprovedRequest = false;
            if (currentUserId.HasValue)
            {
                AppUser? currentUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == currentUserId.Value);
                isUserVerified = currentUser != null && (currentUser.IsIdVerified || currentUser.Role == "Admin");

                isSaved = await _db.SavedListings
                    .AnyAsync(s => s.UserId == currentUserId.Value && s.AccommodationId == accommodationId);

                hasPendingRequest = await _db.RentalRequests
                    .AnyAsync(r => r.StudentId == currentUserId.Value && r.AccommodationId == accommodationId && r.Status == "Pending");

                hasApprovedRequest = await _db.RentalRequests
                    .AnyAsync(r => r.StudentId == currentUserId.Value && r.AccommodationId == accommodationId && r.Status == "Approved");
            }

            return new ListingDetailsViewModel
            {
                Listing = listing,
                Amenities = amenities,
                Reviews = sortedReviews.ToList(),
                ReviewSort = reviewSort,
                StarCounts = ComputeStarBreakdown(listing.ReviewCount, listing.AverageRating, visibleReviews),
                IsSaved = isSaved,
                IsCurrentUserVerified = isUserVerified,
                HasPendingRentRequest = hasPendingRequest,
                HasApprovedRentRequest = hasApprovedRequest,
                LandlordInitials = MessagingService.ComputeInitials(listing.Landlord?.FullName ?? "L")
            };
        }

        public async Task<int?> MarkReviewHelpfulAsync(int reviewId)
        {
            TenantReview? review = await _db.TenantReviews
                .FirstOrDefaultAsync(r => r.Id == reviewId && r.ModerationStatus != "Removed");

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

            DateTime nowUtc = DateTime.UtcNow;

            _db.RentalRequests.Add(new RentalRequest
            {
                StudentId = studentId,
                AccommodationId = accommodationId,
                MoveInLabel = "Jan 2027",
                Status = "Pending",
                RequestedAt = nowUtc
            });

            if (listing.Landlord == null || listing.Landlord.NotifyRentalUpdates)
            {
                _db.Notifications.Add(new UserNotification
                {
                    UserId = listing.LandlordId,
                    Category = "Requests",
                    IconType = "approved",
                    TimeGroup = "Today",
                    Title = $"{FormatPublicReviewerName(student.FullName)} requested to rent {listing.Title}",
                    Body = "Verified student · Move-in Jan 2027",
                    TimeLabel = DateTime.Now.ToString("h:mm tt"),
                    ActionLabel = "View request",
                    ActionUrl = "/Landlord/Dashboard",
                    IsRead = false,
                    CreatedAt = nowUtc
                });
            }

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
                IsReviewerVerified = user != null && (user.IsIdVerified || user.Role == "Admin"),
                PublicReviewerName = FormatPublicReviewerName(user?.FullName ?? "Verified Student"),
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
                .Include(a => a.Landlord)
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

                DateTime nowUtc = DateTime.UtcNow;
                string reviewerPublicName = FormatPublicReviewerName(user.FullName);

                var review = new TenantReview
                {
                    AccommodationId = listing.Id,
                    ReviewerName = reviewerPublicName,
                    StayPeriod = "Stayed Aug 2025 – Jun 2026",
                    ReviewMonthLabel = DateTime.Now.ToString("MMM yyyy"),
                    Rating = model.Rating,
                    HighlightsCsv = highlightsCsv,
                    Comment = trimmedComment,
                    HelpfulCount = 0,
                    ModerationStatus = "Published",
                    CreatedAt = nowUtc
                };

                _db.TenantReviews.Add(review);

                decimal totalPoints = (listing.AverageRating * listing.ReviewCount) + model.Rating;
                listing.ReviewCount += 1;
                listing.AverageRating = Math.Round(totalPoints / listing.ReviewCount, 1, MidpointRounding.AwayFromZero);

                string snippet = trimmedComment.Length > 75
                    ? trimmedComment[..75] + "..."
                    : trimmedComment;

                _db.Notifications.Add(new UserNotification
                {
                    UserId = listing.LandlordId,
                    Category = "Reviews",
                    IconType = "star",
                    TimeGroup = "Today",
                    Title = $"{reviewerPublicName} left a {model.Rating}-star review",
                    Body = $"{listing.Title} · {snippet}",
                    TimeLabel = DateTime.Now.ToString("h:mm tt"),
                    ActionLabel = "View review",
                    ActionUrl = $"/Listings/Details/{listing.Id}#reviewsSection",
                    IsRead = false,
                    CreatedAt = nowUtc
                });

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

        public async Task<CompareViewModel> GetCompareDataAsync(
            IReadOnlyList<int>? requestedIds = null,
            bool showOnlyDifferences = true,
            bool useDefaultWhenNull = true)
        {
            List<Accommodation> orderedListings = new();
            bool usedDefaults = false;

            if (requestedIds != null && requestedIds.Count > 0)
            {
                List<int> distinctIds = requestedIds
                    .Where(id => id > 0)
                    .Distinct()
                    .Take(CompareViewModel.MaxCompareItems)
                    .ToList();

                List<Accommodation> fetched = await _db.Accommodations
                    .Include(a => a.University)
                    .Include(a => a.Landlord)
                    .Where(a => a.IsActive && distinctIds.Contains(a.Id))
                    .ToListAsync();

                foreach (int id in distinctIds)
                {
                    Accommodation? match = fetched.FirstOrDefault(a => a.Id == id);
                    if (match != null)
                    {
                        orderedListings.Add(match);
                    }
                }
            }
            else if (useDefaultWhenNull)
            {
                usedDefaults = true;
                orderedListings = await _db.Accommodations
                    .Include(a => a.University)
                    .Include(a => a.Landlord)
                    .Where(a => a.IsActive)
                    .OrderBy(a => a.Id)
                    .Take(CompareViewModel.MaxCompareItems)
                    .ToListAsync();
            }

            var vm = new CompareViewModel
            {
                ShowOnlyDifferences = showOnlyDifferences,
                UsedDefaultSelection = usedDefaults
            };

            if (orderedListings.Count == 0)
            {
                return vm;
            }

            bool canHighlightWinners = orderedListings.Count >= 2;
            decimal minRent = orderedListings.Min(a => a.MonthlyRent);
            decimal maxRent = orderedListings.Max(a => a.MonthlyRent);
            decimal maxRating = orderedListings.Max(a => a.AverageRating);
            decimal minRating = orderedListings.Min(a => a.AverageRating);
            int minDist = orderedListings.Min(a => a.DistanceMeters);
            int maxDist = orderedListings.Max(a => a.DistanceMeters);

            vm.HasPriceDifference = orderedListings.Select(a => a.MonthlyRent).Distinct().Count() > 1;
            vm.HasRatingDifference = orderedListings.Select(a => (a.AverageRating, a.ReviewCount)).Distinct().Count() > 1;
            vm.HasDistanceDifference = orderedListings.Select(a => a.DistanceMeters).Distinct().Count() > 1;
            vm.HasTypeDifference = orderedListings.Select(a => a.AccommodationType).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;
            vm.HasDormTypeDifference = orderedListings.Select(a => a.DormType).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;
            vm.HasRoomDifference = orderedListings.Select(a => a.RoomType).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;
            vm.HasSlotsDifference = orderedListings.Select(a => $"{a.AvailableSlots}/{a.TotalSlots}").Distinct().Count() > 1;
            vm.HasDepositDifference = orderedListings.Select(a => a.DepositTerms).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;
            vm.HasAdvanceDifference = orderedListings.Select(a => a.AdvancePaymentTerms).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1;

            var parsedAmenitySets = new List<HashSet<string>>();

            foreach (Accommodation acc in orderedListings)
            {
                string landlordFull = acc.Landlord?.FullName ?? "Landlord";
                string landlordDisplay = landlordFull.EndsWith('.')
                    ? landlordFull
                    : FormatPublicReviewerName(landlordFull);

                vm.Items.Add(new CompareItemViewModel
                {
                    Listing = acc,
                    LandlordShortName = landlordDisplay,
                    IsVerifiedLandlord = acc.Landlord?.IsIdVerified ?? true,
                    IsLowestPrice = canHighlightWinners && minRent < maxRent && acc.MonthlyRent == minRent,
                    IsHighestRated = canHighlightWinners && maxRating > 0 && maxRating > minRating && acc.AverageRating == maxRating,
                    IsClosest = canHighlightWinners && minDist < maxDist && acc.DistanceMeters == minDist
                });

                var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (string raw in (acc.AmenitiesCsv ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    string normalized = raw.Equals("Air-conditioning", StringComparison.OrdinalIgnoreCase)
                        ? "Air conditioning"
                        : raw;
                    set.Add(normalized);
                }

                parsedAmenitySets.Add(set);
            }

            foreach (string amenity in StandardComparisonAmenities)
            {
                List<bool> flags = parsedAmenitySets.Select(s => s.Contains(amenity)).ToList();
                bool allHave = flags.Count >= 2 && flags.All(x => x);
                bool anyDiff = flags.Distinct().Count() > 1;

                if (allHave)
                {
                    vm.CommonAmenities.Add(amenity);
                }

                vm.AmenityRows.Add(new CompareAmenityRowViewModel
                {
                    Name = amenity,
                    IncludedPerItem = flags,
                    IsIncludedInAll = allHave,
                    HasDifference = anyDiff
                });
            }

            vm.HiddenAmenitiesSummary = BuildCommonAmenitiesSentence(vm.CommonAmenities, orderedListings.Count);
            return vm;
        }

        private static string BuildCommonAmenitiesSentence(List<string> common, int itemCount)
        {
            if (common.Count == 0 || itemCount < 2)
            {
                return string.Empty;
            }

            string names = common.Count switch
            {
                1 => common[0],
                2 => $"{common[0]} and {common[1]}",
                _ => $"{string.Join(", ", common.Take(common.Count - 1))}, and {common[^1]}"
            };

            string groupWord = itemCount == 2 ? "both" : (itemCount == 3 ? "all three" : "all selected places");
            string verb = common.Count == 1 ? "is" : "are";
            string pronoun = common.Count == 1 ? "it is" : "they are";

            return $"{names} {verb} included in {groupWord}, so {pronoun} hidden.";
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