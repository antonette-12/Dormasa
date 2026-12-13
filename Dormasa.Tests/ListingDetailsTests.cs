using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class ListingDetailsTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static async Task<(Accommodation Listing, TenantReview FirstReview, AppUser VerifiedStudent, AppUser UnverifiedStudent)> SeedDetailsDataAsync(ApplicationDbContext db)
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
                FullName = "New Student",
                Email = "new@school.edu",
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
                Description = "Female-only dorm near campus.",
                AverageRating = 4.8m,
                ReviewCount = 52,
                AvailableSlots = 3,
                TotalSlots = 12,
                AmenitiesCsv = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included"
            };

            db.Accommodations.Add(sampaguita);
            await db.SaveChangesAsync();

            var reviewMaria = new TenantReview
            {
                AccommodationId = sampaguita.Id,
                ReviewerName = "Maria S.",
                StayPeriod = "Stayed Aug 2025 – Jun 2026",
                ReviewMonthLabel = "Jul 2026",
                Rating = 5,
                Comment = "Quiet at night.",
                HelpfulCount = 4,
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            };

            var reviewCarla = new TenantReview
            {
                AccommodationId = sampaguita.Id,
                ReviewerName = "Carla D.",
                StayPeriod = "Stayed Aug 2024 – Jun 2025",
                ReviewMonthLabel = "Jun 2025",
                Rating = 5,
                Comment = "Felt safe because of the guard.",
                HelpfulCount = 6,
                CreatedAt = DateTime.UtcNow.AddDays(-300)
            };

            db.TenantReviews.AddRange(reviewMaria, reviewCarla);
            await db.SaveChangesAsync();

            return (sampaguita, reviewMaria, verifiedStudent, unverifiedStudent);
        }

        [Test]
        public void EstimatedWalkMinutes_250Meters_Returns3Minutes()
        {
            var listing = new Accommodation { DistanceMeters = 250 };
            Assert.That(listing.EstimatedWalkMinutes, Is.EqualTo(3));
        }

        [Test]
        public void ComputeStarBreakdown_52ReviewsAt4Point8_Returns44And6And2()
        {
            Dictionary<int, int> counts = AccommodationService.ComputeStarBreakdown(52, 4.8m, new List<TenantReview>());

            Assert.That(counts[5], Is.EqualTo(44));
            Assert.That(counts[4], Is.EqualTo(6));
            Assert.That(counts[3], Is.EqualTo(2));
            Assert.That(counts[2], Is.EqualTo(0));
            Assert.That(counts[1], Is.EqualTo(0));
        }

        [Test]
        public async Task GetListingDetailsAsync_SortByMostHelpful_OrdersReviewsByHelpfulCount()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (listing, _, _, _) = await SeedDetailsDataAsync(db);
            var service = new AccommodationService(db);

            // Act
            ListingDetailsViewModel? vm = await service.GetListingDetailsAsync(listing.Id, reviewSort: "MostHelpful");

            // Assert
            Assert.That(vm, Is.Not.Null);
            Assert.That(vm!.Amenities.Count, Is.EqualTo(6));
            Assert.That(vm.Reviews.First().ReviewerName, Is.EqualTo("Carla D."));
        }

        [Test]
        public async Task MarkReviewHelpfulAsync_ValidReview_IncrementsHelpfulCount()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (_, reviewMaria, _, _) = await SeedDetailsDataAsync(db);
            var service = new AccommodationService(db);

            // Act
            int? updated = await service.MarkReviewHelpfulAsync(reviewMaria.Id);

            // Assert
            Assert.That(updated, Is.EqualTo(5));
        }

        [Test]
        public async Task SubmitRentalRequestAsync_UnverifiedVsVerifiedStudent_EnforcesIdVerification()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (listing, _, verifiedStudent, unverifiedStudent) = await SeedDetailsDataAsync(db);
            var service = new AccommodationService(db);

            // Act
            var blocked = await service.SubmitRentalRequestAsync(unverifiedStudent.Id, listing.Id);
            var allowed = await service.SubmitRentalRequestAsync(verifiedStudent.Id, listing.Id);

            // Assert
            Assert.That(blocked.Success, Is.False);
            Assert.That(allowed.Success, Is.True);
            Assert.That(await db.RentalRequests.CountAsync(), Is.EqualTo(1));
        }
    }
}