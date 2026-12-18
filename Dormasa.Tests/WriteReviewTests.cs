using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class WriteReviewTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static async Task<(Accommodation Listing, AppUser VerifiedStudent, AppUser UnverifiedStudent)> SeedReviewTargetAsync(ApplicationDbContext db)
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

            var verifiedStudent = new AppUser
            {
                FullName = "Malou Wang",
                Email = "malou.wang@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var unverifiedStudent = new AppUser
            {
                FullName = "Kyuzhel Manginday",
                Email = "kyuzhel.manginday@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Student",
                IsIdVerified = false,
                AccountStatus = "Active"
            };

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            db.Users.AddRange(landlord, verifiedStudent, unverifiedStudent);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            var listing = new Accommodation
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
                AverageRating = 4.0m,
                ReviewCount = 1
            };

            db.Accommodations.Add(listing);
            await db.SaveChangesAsync();

            return (listing, verifiedStudent, unverifiedStudent);
        }

        [Test]
        public void FormatPublicReviewerName_FullNames_FormatsFirstNameAndInitial()
        {
            Assert.That(AccommodationService.FormatPublicReviewerName("Malou Wang"), Is.EqualTo("Malou W."));
            Assert.That(AccommodationService.FormatPublicReviewerName("Haytham Ezio"), Is.EqualTo("Haytham E."));
        }

        [Test]
        public async Task AddReviewAsync_CommentShorterThan20Chars_ReturnsValidationError()
        {
            using var db = CreateInMemoryContext();
            var (listing, verifiedStudent, _) = await SeedReviewTargetAsync(db);
            var service = new AccommodationService(db);

            var shortModel = new WriteReviewViewModel
            {
                AccommodationId = listing.Id,
                Rating = 4,
                Comment = "Good place."
            };

            var result = await service.AddReviewAsync(verifiedStudent.Id, shortModel);

            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Does.Contain("at least 20 characters"));
            Assert.That(await db.TenantReviews.CountAsync(), Is.EqualTo(0));
        }

        [Test]
        public async Task AddReviewAsync_UnverifiedUser_BlocksReviewSubmission()
        {
            using var db = CreateInMemoryContext();
            var (listing, _, unverifiedStudent) = await SeedReviewTargetAsync(db);
            var service = new AccommodationService(db);

            var model = new WriteReviewViewModel
            {
                AccommodationId = listing.Id,
                Rating = 5,
                Comment = "Really clean rooms and walking distance to campus!"
            };

            var result = await service.AddReviewAsync(unverifiedStudent.Id, model);

            Assert.That(result.Success, Is.False);
            Assert.That(await db.TenantReviews.CountAsync(), Is.EqualTo(0));
        }

        [Test]
        public async Task AddReviewAsync_ValidVerifiedReview_SavesReviewAndUpdatesListingStats()
        {
            using var db = CreateInMemoryContext();
            var (listing, verifiedStudent, _) = await SeedReviewTargetAsync(db);
            var service = new AccommodationService(db);

            var model = new WriteReviewViewModel
            {
                AccommodationId = listing.Id,
                Rating = 5,
                Highlights = new List<string> { "Cleanliness", "Safety" },
                Comment = "Super clean rooms and very safe evening guard duty near PUP!"
            };

            var result = await service.AddReviewAsync(verifiedStudent.Id, model);
            Accommodation updatedListing = await db.Accommodations.FirstAsync(a => a.Id == listing.Id);

            Assert.That(result.Success, Is.True);
            Assert.That(result.Review, Is.Not.Null);
            Assert.That(result.Review!.ReviewerName, Is.EqualTo("Malou W."));
            Assert.That(result.Review.HighlightsCsv, Is.EqualTo("Cleanliness, Safety"));
            Assert.That(updatedListing.ReviewCount, Is.EqualTo(2));
            Assert.That(updatedListing.AverageRating, Is.EqualTo(4.5m));
        }
    }
}
