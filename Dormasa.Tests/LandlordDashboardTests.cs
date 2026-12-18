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

        private static async Task<(AppUser Landlord, Accommodation ActiveListing, Accommodation DraftListing, RentalRequest Request)> SeedLandlordPortfolioAsync(ApplicationDbContext db)
        {
            var landlord = new AppUser
            {
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var student = new AppUser
            {
                FullName = "Fretty Mae Domingo",
                Email = "frettymae.domingo@gmail.com",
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

            db.Users.AddRange(landlord, student);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            var activeListing = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = landlord.Id,
                Title = "Studio Type Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 7500m,
                DistanceMeters = 250,
                Address = "1920 Road 5, Sta. Mesa",
                AverageRating = 4.8m,
                ReviewCount = 12,
                AvailableSlots = 1,
                TotalSlots = 4,
                ListingStatus = "Active",
                IsActive = true
            };

            var fullListing = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = landlord.Id,
                Title = "Solo Dorm Room",
                AccommodationType = "Condo unit",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 2967m,
                DistanceMeters = 299,
                Address = "Teresa St., Sta. Mesa",
                AverageRating = 4.5m,
                ReviewCount = 8,
                AvailableSlots = 0,
                TotalSlots = 4,
                ListingStatus = "Full",
                IsActive = false
            };

            var draftStudio = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = landlord.Id,
                Title = "Pureza Apartment Draft",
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

            db.Accommodations.AddRange(activeListing, fullListing, draftStudio);
            await db.SaveChangesAsync();

            var request = new RentalRequest
            {
                AccommodationId = activeListing.Id,
                StudentId = student.Id,
                MoveInLabel = "Jan 2027",
                Status = "Pending"
            };
            db.RentalRequests.Add(request);

            var conv = new Conversation
            {
                StudentId = student.Id,
                LandlordId = landlord.Id,
                AccommodationId = activeListing.Id
            };
            db.Conversations.Add(conv);
            await db.SaveChangesAsync();

            db.ChatMessages.AddRange(
                new ChatMessage { ConversationId = conv.Id, SenderId = student.Id, Content = "Msg 1", IsRead = false },
                new ChatMessage { ConversationId = conv.Id, SenderId = student.Id, Content = "Msg 2", IsRead = false });

            await db.SaveChangesAsync();
            return (landlord, activeListing, draftStudio, request);
        }

        [Test]
        public async Task GetDashboardAsync_ComputesKpisAndAverageRatingCorrectly()
        {
            using var db = CreateInMemoryContext();
            var (landlord, _, _, _) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            LandlordDashboardViewModel vm = await service.GetDashboardAsync(landlord.Id);

            Assert.That(vm.FirstName, Is.EqualTo("Jhunalyn"));
            Assert.That(vm.ActiveListingsCount, Is.EqualTo(2));
            Assert.That(vm.OpenRequestsCount, Is.EqualTo(1));
            Assert.That(vm.UnreadMessagesCount, Is.EqualTo(2));
            Assert.That(vm.OverallAverageRating, Is.EqualTo(4.7m));
            Assert.That(vm.Listings.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task ApproveRequestAsync_LastAvailableSlot_MarksRequestApprovedAndListingFull()
        {
            using var db = CreateInMemoryContext();
            var (landlord, activeListing, _, request) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            var result = await service.ApproveRequestAsync(landlord.Id, request.Id);
            RentalRequest updatedReq = await db.RentalRequests.FirstAsync(r => r.Id == request.Id);
            Accommodation updatedListing = await db.Accommodations.FirstAsync(a => a.Id == activeListing.Id);

            Assert.That(result.Success, Is.True);
            Assert.That(updatedReq.Status, Is.EqualTo("Approved"));
            Assert.That(updatedListing.AvailableSlots, Is.EqualTo(0));
            Assert.That(updatedListing.ListingStatus, Is.EqualTo("Full"));
            Assert.That(updatedListing.IsActive, Is.False);
        }

        [Test]
        public async Task DeclineRequestAsync_ValidPendingRequest_MarksDeclinedWithoutChangingSlots()
        {
            using var db = CreateInMemoryContext();
            var (landlord, activeListing, _, request) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            var result = await service.DeclineRequestAsync(landlord.Id, request.Id);
            RentalRequest updatedReq = await db.RentalRequests.FirstAsync(r => r.Id == request.Id);
            Accommodation updatedListing = await db.Accommodations.FirstAsync(a => a.Id == activeListing.Id);

            Assert.That(result.Success, Is.True);
            Assert.That(updatedReq.Status, Is.EqualTo("Declined"));
            Assert.That(updatedListing.AvailableSlots, Is.EqualTo(1));
        }

        [Test]
        public async Task DeleteListingAsync_OwnedDraftListing_RemovesListingFromDatabase()
        {
            using var db = CreateInMemoryContext();
            var (landlord, _, draftStudio, _) = await SeedLandlordPortfolioAsync(db);
            var service = new LandlordService(db);

            bool deleted = await service.DeleteListingAsync(landlord.Id, draftStudio.Id);

            Assert.That(deleted, Is.True);
            Assert.That(await db.Accommodations.CountAsync(), Is.EqualTo(2));
        }
    }
}
