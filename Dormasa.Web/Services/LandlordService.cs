using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dormasa.Web.Services
{
    public class LandlordService : ILandlordService
    {
        public const long MaxPhotoBytes = 5 * 1024 * 1024;
        public const int MaxPhotosPerListing = 10;
        private const double EarthRadiusKm = 6371.0;

        private static readonly HashSet<string> AllowedPhotoExt = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png"
        };

        private static readonly Dictionary<string, string> CanonicalTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Bedspace"] = "Bedspace",
            ["Condo unit"] = "Condo unit",
            ["Apartment"] = "Apartment"
        };

        private static readonly HashSet<string> AllowedDormTypes = new() { "Male-only", "Female-only", "Co-ed" };
        private static readonly HashSet<string> AllowedRoomTypes = new() { "Private", "Shared" };

        private readonly ApplicationDbContext _db;

        public LandlordService(ApplicationDbContext db)
        {
            _db = db;
        }

        public static double CalculateRadiusDistanceKm(
            double campusLat,
            double campusLng,
            double pinLat,
            double pinLng)
        {
            double dLat = DegreesToRadians(pinLat - campusLat);
            double dLng = DegreesToRadians(pinLng - campusLng);

            double lat1Rad = DegreesToRadians(campusLat);
            double lat2Rad = DegreesToRadians(pinLat);

            double a = Math.Sin(dLat / 2.0) * Math.Sin(dLat / 2.0) +
                       Math.Cos(lat1Rad) * Math.Cos(lat2Rad) *
                       Math.Sin(dLng / 2.0) * Math.Sin(dLng / 2.0);

            double c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
            return Math.Max(0.0, EarthRadiusKm * c);
        }

        public static int CalculateRadiusDistanceMeters(
            double campusLat,
            double campusLng,
            double pinLat,
            double pinLng)
        {
            double km = CalculateRadiusDistanceKm(campusLat, campusLng, pinLat, pinLng);
            return Math.Clamp((int)Math.Round(km * 1000.0), 0, 50000);
        }

        private static double DegreesToRadians(double degrees)
        {
            return degrees * (Math.PI / 180.0);
        }

        public async Task<LandlordDashboardViewModel> GetDashboardAsync(int landlordId)
        {
            AppUser? landlord = await _db.Users.FirstOrDefaultAsync(u => u.Id == landlordId);
            string firstName = (landlord?.FullName ?? "Landlord")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault() ?? "Landlord";

            List<Accommodation> listings = await _db.Accommodations
                .Include(a => a.University)
                .Where(a => a.LandlordId == landlordId)
                .OrderBy(a => a.ListingStatus == "Active" ? 0 : (a.ListingStatus == "Full" ? 1 : 2))
                .ThenBy(a => a.Id)
                .ToListAsync();

            List<RentalRequest> pending = await _db.RentalRequests
                .Include(r => r.Student)
                .Include(r => r.Accommodation)
                .Where(r => r.Accommodation != null && r.Accommodation.LandlordId == landlordId && r.Status == "Pending")
                .OrderByDescending(r => r.RequestedAt)
                .ToListAsync();

            int unreadMessages = await GetUnreadMessageCountAsync(landlordId);

            List<Accommodation> ratedListings = listings.Where(a => a.ReviewCount > 0).ToList();
            decimal overallRating = ratedListings.Count > 0
                ? Math.Round(ratedListings.Average(a => a.AverageRating), 1, MidpointRounding.AwayFromZero)
                : 0m;

            List<RentalRequestItem> requestItems = pending.Select(r =>
            {
                string studentFull = r.Student?.FullName ?? "Student";
                return new RentalRequestItem
                {
                    RequestId = r.Id,
                    StudentId = r.StudentId,
                    StudentPublicName = AccommodationService.FormatPublicReviewerName(studentFull),
                    StudentInitials = MessagingService.ComputeInitials(studentFull),
                    StudentIsVerified = r.Student?.IsIdVerified ?? false,
                    AccommodationId = r.AccommodationId,
                    AccommodationTitle = r.Accommodation?.Title ?? "Listing",
                    MoveInLabel = r.MoveInLabel
                };
            }).ToList();

            return new LandlordDashboardViewModel
            {
                FirstName = firstName,
                IsLandlordVerified = landlord == null || landlord.IsIdVerified || landlord.Role == "Admin",
                ActiveListingsCount = listings.Count(a => a.ListingStatus != "Draft"),
                OpenRequestsCount = requestItems.Count,
                UnreadMessagesCount = unreadMessages,
                OverallAverageRating = overallRating,
                PendingRequests = requestItems,
                Listings = listings
            };
        }

        public async Task<int> GetUnreadMessageCountAsync(int userId)
        {
            return await _db.ChatMessages
                .Include(m => m.Conversation)
                .CountAsync(m =>
                    m.Conversation != null &&
                    (m.Conversation.LandlordId == userId || m.Conversation.StudentId == userId) &&
                    m.SenderId != userId &&
                    !m.IsRead);
        }

        public async Task<(bool Success, string Message)> ApproveRequestAsync(int landlordId, int requestId)
        {
            RentalRequest? request = await _db.RentalRequests
                .Include(r => r.Accommodation)
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null || request.Accommodation == null || request.Accommodation.LandlordId != landlordId)
            {
                return (false, "Rental request not found.");
            }

            if (request.Status != "Pending")
            {
                return (false, "This rental request has already been processed.");
            }

            if (request.Accommodation.AvailableSlots <= 0)
            {
                return (false, "No slots are available to approve this request.");
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                request.Status = "Approved";
                request.Accommodation.AvailableSlots -= 1;

                if (request.Accommodation.AvailableSlots <= 0)
                {
                    request.Accommodation.AvailableSlots = 0;
                    request.Accommodation.ListingStatus = "Full";
                    request.Accommodation.IsActive = false;
                }

                if (request.Student == null || request.Student.NotifyRentalUpdates)
                {
                    _db.Notifications.Add(new UserNotification
                    {
                        UserId = request.StudentId,
                        Category = "Requests",
                        IconType = "approved",
                        TimeGroup = "Today",
                        Title = "Your rental request was approved",
                        Body = $"{request.Accommodation.Title} · Move-in {request.MoveInLabel}",
                        TimeLabel = DateTime.Now.ToString("h:mm tt"),
                        ActionLabel = "View details",
                        ActionUrl = $"/Listings/Details/{request.AccommodationId}",
                        IsRead = false,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                string studentName = AccommodationService.FormatPublicReviewerName(request.Student?.FullName ?? "Student");
                return (true, $"Approved {studentName}'s rental request for {request.Accommodation.Title}.");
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

        public async Task<(bool Success, string Message)> DeclineRequestAsync(int landlordId, int requestId)
        {
            RentalRequest? request = await _db.RentalRequests
                .Include(r => r.Accommodation)
                .Include(r => r.Student)
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null || request.Accommodation == null || request.Accommodation.LandlordId != landlordId)
            {
                return (false, "Rental request not found.");
            }

            if (request.Status != "Pending")
            {
                return (false, "This rental request has already been processed.");
            }

            request.Status = "Declined";

            if (request.Student == null || request.Student.NotifyRentalUpdates)
            {
                _db.Notifications.Add(new UserNotification
                {
                    UserId = request.StudentId,
                    Category = "Requests",
                    IconType = "reply",
                    TimeGroup = "Today",
                    Title = $"Update on your request for {request.Accommodation.Title}",
                    Body = "Your rental request was declined by the landlord.",
                    TimeLabel = DateTime.Now.ToString("h:mm tt"),
                    ActionLabel = "Browse places",
                    ActionUrl = "/Home/Index",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();

            string studentName = AccommodationService.FormatPublicReviewerName(request.Student?.FullName ?? "Student");
            return (true, $"Declined {studentName}'s request.");
        }

        public async Task<int?> OpenConversationForRequestAsync(int landlordId, int requestId)
        {
            RentalRequest? request = await _db.RentalRequests
                .Include(r => r.Accommodation)
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null || request.Accommodation == null || request.Accommodation.LandlordId != landlordId)
            {
                return null;
            }

            Conversation? existing = await _db.Conversations.FirstOrDefaultAsync(c =>
                c.StudentId == request.StudentId &&
                c.LandlordId == landlordId &&
                (c.AccommodationId == request.AccommodationId || c.AccommodationId == null));

            if (existing != null)
            {
                if (!existing.AccommodationId.HasValue)
                {
                    existing.AccommodationId = request.AccommodationId;
                    await _db.SaveChangesAsync();
                }
                return existing.Id;
            }

            var created = new Conversation
            {
                StudentId = request.StudentId,
                LandlordId = landlordId,
                AccommodationId = request.AccommodationId,
                LastMessageAt = DateTime.UtcNow
            };

            _db.Conversations.Add(created);
            await _db.SaveChangesAsync();
            return created.Id;
        }

        public async Task<bool> ToggleDraftStatusAsync(int landlordId, int accommodationId)
        {
            Accommodation? listing = await _db.Accommodations
                .FirstOrDefaultAsync(a => a.Id == accommodationId && a.LandlordId == landlordId);

            if (listing == null)
            {
                return false;
            }

            if (listing.ListingStatus == "Draft")
            {
                AppUser? landlord = await _db.Users.FirstOrDefaultAsync(u => u.Id == landlordId);
                if (landlord != null && !landlord.IsIdVerified && landlord.Role != "Admin")
                {
                    return false;
                }

                if (listing.AvailableSlots <= 0)
                {
                    listing.AvailableSlots = Math.Max(1, listing.TotalSlots);
                }
                listing.ListingStatus = "Active";
                listing.IsActive = true;
            }
            else
            {
                listing.ListingStatus = "Draft";
                listing.IsActive = false;
            }

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteListingAsync(int landlordId, int accommodationId)
        {
            Accommodation? listing = await _db.Accommodations
                .FirstOrDefaultAsync(a => a.Id == accommodationId && a.LandlordId == landlordId);

            if (listing == null)
            {
                return false;
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                List<Conversation> linkedConversations = await _db.Conversations
                    .Where(c => c.AccommodationId == accommodationId)
                    .ToListAsync();

                if (linkedConversations.Count > 0)
                {
                    List<int> convIds = linkedConversations.Select(c => c.Id).ToList();
                    List<ChatMessage> linkedMessages = await _db.ChatMessages
                        .Where(m => convIds.Contains(m.ConversationId))
                        .ToListAsync();

                    if (linkedMessages.Count > 0)
                    {
                        _db.ChatMessages.RemoveRange(linkedMessages);
                    }

                    _db.Conversations.RemoveRange(linkedConversations);
                }

                List<RentalRequest> linkedRequests = await _db.RentalRequests
                    .Where(r => r.AccommodationId == accommodationId)
                    .ToListAsync();

                if (linkedRequests.Count > 0)
                {
                    _db.RentalRequests.RemoveRange(linkedRequests);
                }

                List<ViewingBooking> linkedViewings = await _db.ViewingBookings
                    .Where(v => v.AccommodationId == accommodationId)
                    .ToListAsync();

                if (linkedViewings.Count > 0)
                {
                    _db.ViewingBookings.RemoveRange(linkedViewings);
                }

                _db.Accommodations.Remove(listing);
                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                return true;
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

        public async Task<PostListingViewModel?> GetPostListingModelAsync(int landlordId, int? listingId = null)
        {
            AppUser? landlord = await _db.Users.FirstOrDefaultAsync(u => u.Id == landlordId);
            bool isVerified = landlord == null || landlord.IsIdVerified || landlord.Role == "Admin";

            List<University> universities = await _db.Universities.OrderBy(u => u.Id).ToListAsync();
            University? defaultUni = universities.FirstOrDefault(u => u.ShortName == "PUP Sta. Mesa")
                ?? universities.FirstOrDefault();

            if (!listingId.HasValue)
            {
                double baseLat = defaultUni?.Latitude ?? 14.5979;
                double baseLng = defaultUni?.Longitude ?? 121.0108;
                double pinLat = Math.Round(baseLat + 0.0022, 6);
                double pinLng = Math.Round(baseLng + 0.0005, 6);

                return new PostListingViewModel
                {
                    AccommodationType = "Bedspace",
                    DormType = "Co-ed",
                    RoomType = "Shared",
                    UniversityId = defaultUni?.Id ?? 0,
                    Latitude = pinLat,
                    Longitude = pinLng,
                    DistanceMeters = CalculateRadiusDistanceMeters(baseLat, baseLng, pinLat, pinLng),
                    ExistingPlaceholderPhotos = 0,
                    IsLandlordVerified = isVerified,
                    Universities = universities
                };
            }

            Accommodation? existing = await _db.Accommodations
                .Include(a => a.University)
                .FirstOrDefaultAsync(a => a.Id == listingId.Value && a.LandlordId == landlordId);

            if (existing == null)
            {
                return null;
            }

            List<string> existingUrls = (existing.PhotoUrlsCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Take(MaxPhotosPerListing)
                .ToList();

            if (existingUrls.Count == 0 && !string.IsNullOrWhiteSpace(existing.ImageUrl))
            {
                existingUrls.Add(existing.ImageUrl);
            }

            int placeholderCount = existingUrls.Count == 0
                ? Math.Clamp(existing.PhotoCount, 0, MaxPhotosPerListing)
                : 0;

            List<string> amenities = (existing.AmenitiesCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            string mappedType = CanonicalTypes.TryGetValue(existing.AccommodationType ?? string.Empty, out string? canonical)
                ? canonical
                : "Bedspace";

            double uniLat = existing.University?.Latitude ?? defaultUni?.Latitude ?? 14.5979;
            double uniLng = existing.University?.Longitude ?? defaultUni?.Longitude ?? 121.0108;

            double resolvedLat = existing.Latitude
                ?? Math.Round(uniLat + ((existing.DistanceMeters > 0 ? existing.DistanceMeters : 250) / 111320.0), 6);
            double resolvedLng = existing.Longitude ?? uniLng;

            return new PostListingViewModel
            {
                Id = existing.Id,
                Title = existing.Title == "Untitled draft listing" ? string.Empty : existing.Title,
                AccommodationType = mappedType,
                DormType = existing.DormType,
                RoomType = existing.RoomType,
                BedsPerRoom = existing.RoomType == "Private" ? null : (existing.BedsPerRoom > 0 ? existing.BedsPerRoom : null),
                UniversityId = existing.UniversityId,
                DistanceMeters = existing.DistanceMeters,
                Latitude = resolvedLat,
                Longitude = resolvedLng,
                Address = existing.Address == "Address pending" ? string.Empty : existing.Address,
                MonthlyRent = existing.MonthlyRent,
                DepositTerms = existing.DepositTerms,
                AdvancePaymentTerms = existing.AdvancePaymentTerms,
                TotalSlots = existing.TotalSlots,
                AvailableSlots = existing.AvailableSlots,
                ExistingPhotoUrls = existingUrls,
                ExistingPlaceholderPhotos = placeholderCount,
                Amenities = amenities,
                Description = existing.Description,
                IsLandlordVerified = isVerified,
                Universities = universities
            };
        }

        public async Task<(bool Success, string? ErrorMessage, Accommodation? Listing)> SaveListingAsync(
            int landlordId,
            PostListingViewModel model,
            string webRootPath)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            AppUser? landlord = await _db.Users.FirstOrDefaultAsync(u => u.Id == landlordId);
            if (landlord == null)
            {
                return (false, "Landlord account not found.", null);
            }

            if (!landlord.IsIdVerified && landlord.Role != "Admin")
            {
                return (false, "Please verify your ID before posting a listing.", null);
            }

            bool isDraft = string.Equals(model.SubmitAction, "draft", StringComparison.OrdinalIgnoreCase);

            string type = CanonicalTypes.TryGetValue(model.AccommodationType ?? string.Empty, out string? canonicalType)
                ? canonicalType
                : "Bedspace";

            string dormType = AllowedDormTypes.Contains(model.DormType) ? model.DormType : "Co-ed";
            string roomType = AllowedRoomTypes.Contains(model.RoomType) ? model.RoomType : "Shared";

            int beds;
            if (roomType == "Private")
            {
                beds = 1;
            }
            else
            {
                if (!isDraft && (!model.BedsPerRoom.HasValue || model.BedsPerRoom.Value < 1))
                {
                    return (false, "Please enter the number of beds per room for shared rooms.", null);
                }

                beds = Math.Clamp(model.BedsPerRoom ?? 4, 1, 20);
            }

            University? selectedUni = await _db.Universities
                .FirstOrDefaultAsync(u => u.Id == model.UniversityId)
                ?? await _db.Universities.OrderBy(u => u.Id).FirstOrDefaultAsync();

            if (selectedUni == null)
            {
                return (false, "No university is configured in the database.", null);
            }

            List<IFormFile> validUploads = (model.UploadedPhotos ?? new List<IFormFile>())
                .Where(f => f != null && f.Length > 0)
                .ToList();

            foreach (IFormFile photo in validUploads)
            {
                if (photo.Length > MaxPhotoBytes)
                {
                    return (false, "Each photo must be 5 MB or smaller.", null);
                }

                string ext = Path.GetExtension(photo.FileName);
                if (string.IsNullOrWhiteSpace(ext) || !AllowedPhotoExt.Contains(ext))
                {
                    return (false, "Photos must be JPG or PNG files.", null);
                }
            }

            List<string> keptUrls = (model.ExistingPhotoUrls ?? new List<string>())
                .Where(u => !string.IsNullOrWhiteSpace(u))
                .Select(u => u.Trim())
                .ToList();

            int totalPhotos = keptUrls.Count + Math.Max(0, model.ExistingPlaceholderPhotos) + validUploads.Count;
            if (totalPhotos > MaxPhotosPerListing)
            {
                return (false, $"You can upload up to {MaxPhotosPerListing} photos per listing.", null);
            }

            List<string> cleanAmenities = (model.Amenities ?? new List<string>())
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!isDraft)
            {
                if (string.IsNullOrWhiteSpace(model.Title))
                {
                    return (false, "Please enter a listing title before publishing.", null);
                }

                if (string.IsNullOrWhiteSpace(model.Address))
                {
                    return (false, "Please enter the street address before publishing.", null);
                }

                if (!model.MonthlyRent.HasValue || model.MonthlyRent.Value <= 0)
                {
                    return (false, "Monthly rent must be greater than zero.", null);
                }

                if (!model.TotalSlots.HasValue || model.TotalSlots.Value < 1 ||
                    !model.AvailableSlots.HasValue || model.AvailableSlots.Value < 0 ||
                    model.AvailableSlots.Value > model.TotalSlots.Value)
                {
                    return (false, "Available slots must be between 0 and total slots.", null);
                }

                if (totalPhotos < 3)
                {
                    return (false, "At least 3 photos are needed to publish.", null);
                }

                if (cleanAmenities.Count == 0)
                {
                    return (false, "Please select at least one amenity.", null);
                }

                if (string.IsNullOrWhiteSpace(model.Description))
                {
                    return (false, "Please add a description before publishing.", null);
                }
            }

            Accommodation? target;
            if (model.Id.HasValue && model.Id.Value > 0)
            {
                target = await _db.Accommodations
                    .FirstOrDefaultAsync(a => a.Id == model.Id.Value && a.LandlordId == landlordId);

                if (target == null)
                {
                    return (false, "Listing not found.", null);
                }
            }
            else
            {
                target = new Accommodation
                {
                    LandlordId = landlordId,
                    CreatedAt = DateTime.UtcNow
                };
                _db.Accommodations.Add(target);
            }

            var savedNewUrls = new List<string>();
            if (validUploads.Count > 0)
            {
                string uploadsDir = Path.Combine(webRootPath, "uploads", "listings");
                Directory.CreateDirectory(uploadsDir);

                foreach (IFormFile file in validUploads)
                {
                    string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    string fileName = $"listing_{Guid.NewGuid():N}{ext}";
                    string fullPath = Path.Combine(uploadsDir, fileName);

                    await using var stream = new FileStream(fullPath, FileMode.Create);
                    await file.CopyToAsync(stream);
                    savedNewUrls.Add($"/uploads/listings/{fileName}");
                }
            }

            List<string> allUrls = keptUrls.Concat(savedNewUrls).Take(MaxPhotosPerListing).ToList();

            int computedDistanceMeters = model.DistanceMeters;
            if (model.Latitude.HasValue && model.Longitude.HasValue)
            {
                computedDistanceMeters = CalculateRadiusDistanceMeters(
                    selectedUni.Latitude,
                    selectedUni.Longitude,
                    model.Latitude.Value,
                    model.Longitude.Value);
            }

            target.Title = string.IsNullOrWhiteSpace(model.Title) ? "Untitled draft listing" : model.Title.Trim();
            target.AccommodationType = type;
            target.DormType = dormType;
            target.RoomType = roomType;
            target.BedsPerRoom = beds;
            target.RoomCapacityLabel = roomType == "Private"
                ? "Private room"
                : $"Shared, {beds} per room";

            target.UniversityId = selectedUni.Id;
            target.Latitude = model.Latitude;
            target.Longitude = model.Longitude;
            target.DistanceMeters = Math.Max(0, computedDistanceMeters);
            target.Address = string.IsNullOrWhiteSpace(model.Address) ? "Address pending" : model.Address.Trim();

            target.MonthlyRent = model.MonthlyRent.HasValue && model.MonthlyRent.Value > 0
                ? model.MonthlyRent.Value
                : 1000m;
            target.DepositTerms = string.IsNullOrWhiteSpace(model.DepositTerms) ? "1 month" : model.DepositTerms.Trim();
            target.AdvancePaymentTerms = string.IsNullOrWhiteSpace(model.AdvancePaymentTerms) ? "1 month" : model.AdvancePaymentTerms.Trim();

            target.TotalSlots = Math.Max(1, model.TotalSlots ?? 1);
            target.AvailableSlots = Math.Clamp(model.AvailableSlots ?? 0, 0, target.TotalSlots);

            target.AmenitiesCsv = cleanAmenities.Count > 0
                ? string.Join(",", cleanAmenities)
                : string.Empty;

            target.Description = (model.Description ?? string.Empty).Trim();

            if (allUrls.Count > 0)
            {
                target.ImageUrl = allUrls[0];
                target.PhotoUrlsCsv = string.Join(",", allUrls);
            }
            else
            {
                target.ImageUrl = null;
                target.PhotoUrlsCsv = null;
            }

            target.PhotoCount = Math.Clamp(totalPhotos, 0, MaxPhotosPerListing);

            if (isDraft)
            {
                target.ListingStatus = "Draft";
                target.IsActive = false;
            }
            else if (target.AvailableSlots > 0)
            {
                target.ListingStatus = "Active";
                target.IsActive = true;
            }
            else
            {
                target.ListingStatus = "Full";
                target.IsActive = false;
            }

            await _db.SaveChangesAsync();
            return (true, null, target);
        }
    }
}