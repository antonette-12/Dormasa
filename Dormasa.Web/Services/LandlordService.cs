using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dormasa.Web.Services
{
    public class LandlordService : ILandlordService
    {
        private readonly ApplicationDbContext _db;

        public LandlordService(ApplicationDbContext db)
        {
            _db = db;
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
                c.AccommodationId == request.AccommodationId);

            if (existing != null)
            {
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
                    _db.Conversations.RemoveRange(linkedConversations);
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
    }
}