using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class LandlordDashboardTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static async Task<(AppUser Ana, Accommodation ActiveListing, Accommodation DraftListing, RentalRequest Request)> SeedLandlordPortfolioAsync(ApplicationDbContext db)
        {
            var ana = new AppUser
            {
                FullName = "Ana R.",
                Email = "ana.r@dormasa.ph",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var juan = new AppUser
            {
                FullName = "Juan Dela Cruz",
                Email = "student@school.edu",
                PasswordHash = "salt.hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            db.Users.AddRange(ana, juan);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            var activeDorm = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = ana.Id,
                Title = "Sampaguita Dorm",
                AccommodationType = "Dorm",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 4500m,
                DistanceMeters = 250,
                Address = "Teresa St.",
                AverageRating = 4.8m,
                ReviewCount = 52,
                AvailableSlots = 1,
                TotalSlots = 12,
                ListingStatus = "Active",
                IsActive = true
            };

            var fullAnnex = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = ana.Id,
                Title = "Sampaguita Annex",
                AccommodationType = "Dorm",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 4200m,
                DistanceMeters = 300,
                Address = "Teresa Ext.",
                AverageRating = 4.5m,
                ReviewCount = 14,
                AvailableSlots = 0,
                TotalSlots = 8,
                ListingStatus = "Full",
                IsActive = false
            };

            var draftStudio = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = ana.Id,
                Title = "Narra Studio",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 8000m,
                DistanceMeters = 550,
                Address = "Pureza St.",
                AverageRating = 0m,
                ReviewCount = 0,
                AvailableSlots = 0,
                TotalSlots = 1,
                ListingStatus = "Draft",
                IsActive = false
            };

            db.Accommodations.AddRange(activeDorm, fullAnnex, draftStudio);
            await db.SaveChangesAsync();

            var request = new RentalRequest
            {
                AccommodationId = activeDorm.Id,
                StudentId = juan.Id,
                MoveInLabel = "Jan 2027",
                Status = "Pending"
            };
            db.RentalRequests.Add(request);

            var conv = new Conversation
            {
                StudentId = juan.Id,
                LandlordId = ana.Id,
                AccommodationId = activeDorm.Id
            };
            db.Conversations.Add(conv);
            await db.SaveChangesAsync();

            db.ChatMessages.AddRange(
                new ChatMessage { ConversationId = conv.Id, SenderId = juan.Id, Content = "Msg 1", IsRead = false },
                new ChatMessage { ConversationId = conv.Id, SenderId = juan.Id, Content = "Msg 2", IsRead = false });

            await db.SaveChangesAsync();
            return (ana, activeDorm, draftStudio, request);
        }

        [Test]
        public async Task GetDashboardAsync_ComputesKpisAndAverageRatingCorrectly()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, _, _, _) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            // Act
            LandlordDashboardViewModel vm = await service.GetDashboardAsync(ana.Id);

            // Assert
            Assert.That(vm.FirstName, Is.EqualTo("Ana"));
            Assert.That(vm.ActiveListingsCount, Is.EqualTo(2));
            Assert.That(vm.OpenRequestsCount, Is.EqualTo(1));
            Assert.That(vm.UnreadMessagesCount, Is.EqualTo(2));
            Assert.That(vm.OverallAverageRating, Is.EqualTo(4.7m));
            Assert.That(vm.Listings.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task ApproveRequestAsync_LastAvailableSlot_MarksRequestApprovedAndListingFull()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, activeDorm, _, request) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            // Act
            var result = await service.ApproveRequestAsync(ana.Id, request.Id);
            RentalRequest updatedReq = await db.RentalRequests.FirstAsync(r => r.Id == request.Id);
            Accommodation updatedDorm = await db.Accommodations.FirstAsync(a => a.Id == activeDorm.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(updatedReq.Status, Is.EqualTo("Approved"));
            Assert.That(updatedDorm.AvailableSlots, Is.EqualTo(0));
            Assert.That(updatedDorm.ListingStatus, Is.EqualTo("Full"));
            Assert.That(updatedDorm.IsActive, Is.False);
        }

        [Test]
        public async Task DeclineRequestAsync_ValidPendingRequest_MarksDeclinedWithoutChangingSlots()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, activeDorm, _, request) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            // Act
            var result = await service.DeclineRequestAsync(ana.Id, request.Id);
            RentalRequest updatedReq = await db.RentalRequests.FirstAsync(r => r.Id == request.Id);
            Accommodation updatedDorm = await db.Accommodations.FirstAsync(a => a.Id == activeDorm.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(updatedReq.Status, Is.EqualTo("Declined"));
            Assert.That(updatedDorm.AvailableSlots, Is.EqualTo(1));
        }

        [Test]
        public async Task DeleteListingAsync_OwnedDraftListing_RemovesListingFromDatabase()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, _, draftStudio, _) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            // Act
            bool deleted = await service.DeleteListingAsync(ana.Id, draftStudio.Id);

            // Assert
            Assert.That(deleted, Is.True);
            Assert.That(await db.Accommodations.CountAsync(), Is.EqualTo(2));
        }
    }
}