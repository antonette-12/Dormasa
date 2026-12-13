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
                FullName = "Ana R.",
                Email = "ana.r@dormasa.ph",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var verifiedStudent = new AppUser
            {
                FullName = "Juan Dela Cruz",
                Email = "student@school.edu",
                PasswordHash = "salt.hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var unverifiedStudent = new AppUser
            {
                FullName = "Guest Student",
                Email = "guest@school.edu",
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

            var sampaguita = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = landlord.Id,
                Title = "Sampaguita Dorm",
                AccommodationType = "Dorm",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 4500m,
                DistanceMeters = 250,
                Address = "Teresa St.",
                AverageRating = 4.0m,
                ReviewCount = 1
            };

            db.Accommodations.Add(sampaguita);
            await db.SaveChangesAsync();

            return (sampaguita, verifiedStudent, unverifiedStudent);
        }

        [Test]
        public void FormatPublicReviewerName_FullNames_FormatsFirstNameAndInitial()
        {
            Assert.That(AccommodationService.FormatPublicReviewerName("Juan Dela Cruz"), Is.EqualTo("Juan D."));
            Assert.That(AccommodationService.FormatPublicReviewerName("Maria Santos"), Is.EqualTo("Maria S."));
        }

        [Test]
        public async Task AddReviewAsync_CommentShorterThan20Chars_ReturnsValidationError()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (listing, verifiedStudent, _) = await SeedReviewTargetAsync(db);
            var service = new AccommodationService(db);

            var shortModel = new WriteReviewViewModel
            {
                AccommodationId = listing.Id,
                Rating = 4,
                Comment = "Good place."
            };

            // Act
            var result = await service.AddReviewAsync(verifiedStudent.Id, shortModel);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Does.Contain("at least 20 characters"));
            Assert.That(await db.TenantReviews.CountAsync(), Is.EqualTo(0));
        }

        [Test]
        public async Task AddReviewAsync_UnverifiedUser_BlocksReviewSubmission()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (listing, _, unverifiedStudent) = await SeedReviewTargetAsync(db);
            var service = new AccommodationService(db);

            var model = new WriteReviewViewModel
            {
                AccommodationId = listing.Id,
                Rating = 5,
                Comment = "Really clean rooms and walking distance to campus!"
            };

            // Act
            var result = await service.AddReviewAsync(unverifiedStudent.Id, model);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(await db.TenantReviews.CountAsync(), Is.EqualTo(0));
        }

        [Test]
        public async Task AddReviewAsync_ValidVerifiedReview_SavesReviewAndUpdatesListingStats()
        {
            // Arrange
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

            // Act
            var result = await service.AddReviewAsync(verifiedStudent.Id, model);
            Accommodation updatedListing = await db.Accommodations.FirstAsync(a => a.Id == listing.Id);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Review, Is.Not.Null);
            Assert.That(result.Review!.ReviewerName, Is.EqualTo("Juan D."));
            Assert.That(result.Review.HighlightsCsv, Is.EqualTo("Cleanliness, Safety"));
            Assert.That(updatedListing.ReviewCount, Is.EqualTo(2));
            Assert.That(updatedListing.AverageRating, Is.EqualTo(4.5m));
        }
    }
}