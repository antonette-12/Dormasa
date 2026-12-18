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
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var verifiedStudent = new AppUser
            {
                FullName = "Fretty Mae Domingo",
                Email = "frettymae.domingo@gmail.com",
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
                Description = "Studio loft apartment beside PUP Engineering building.",
                AverageRating = 4.8m,
                ReviewCount = 52,
                AvailableSlots = 3,
                TotalSlots = 12,
                AmenitiesCsv = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included"
            };

            db.Accommodations.Add(listing);
            await db.SaveChangesAsync();

            var reviewFirst = new TenantReview
            {
                AccommodationId = listing.Id,
                ReviewerName = "Fretty M.",
                StayPeriod = "Stayed Aug 2025 – Jun 2026",
                ReviewMonthLabel = "Jul 2026",
                Rating = 5,
                Comment = "Quiet at night.",
                HelpfulCount = 4,
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            };

            var reviewSecond = new TenantReview
            {
                AccommodationId = listing.Id,
                ReviewerName = "Malou W.",
                StayPeriod = "Stayed Aug 2024 – Jun 2025",
                ReviewMonthLabel = "Jun 2025",
                Rating = 5,
                Comment = "Felt safe because of the guard.",
                HelpfulCount = 6,
                CreatedAt = DateTime.UtcNow.AddDays(-300)
            };

            db.TenantReviews.AddRange(reviewFirst, reviewSecond);
            await db.SaveChangesAsync();

            return (listing, reviewFirst, verifiedStudent, unverifiedStudent);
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
            using var db = CreateInMemoryContext();
            var (listing, _, _, _) = await SeedDetailsDataAsync(db);
            var service = new AccommodationService(db);

            ListingDetailsViewModel? vm = await service.GetListingDetailsAsync(listing.Id, reviewSort: "MostHelpful");

            Assert.That(vm, Is.Not.Null);
            Assert.That(vm!.Amenities.Count, Is.EqualTo(6));
            Assert.That(vm.Reviews.First().ReviewerName, Is.EqualTo("Malou W."));
        }

        [Test]
        public async Task MarkReviewHelpfulAsync_ValidReview_IncrementsHelpfulCount()
        {
            using var db = CreateInMemoryContext();
            var (_, firstReview, _, _) = await SeedDetailsDataAsync(db);
            var service = new AccommodationService(db);

            int? updated = await service.MarkReviewHelpfulAsync(firstReview.Id);

            Assert.That(updated, Is.EqualTo(5));
        }

        [Test]
        public async Task SubmitRentalRequestAsync_UnverifiedVsVerifiedStudent_EnforcesIdVerification()
        {
            using var db = CreateInMemoryContext();
            var (listing, _, verifiedStudent, unverifiedStudent) = await SeedDetailsDataAsync(db);
            var service = new AccommodationService(db);

            var blocked = await service.SubmitRentalRequestAsync(unverifiedStudent.Id, listing.Id);
            var allowed = await service.SubmitRentalRequestAsync(verifiedStudent.Id, listing.Id);

            Assert.That(blocked.Success, Is.False);
            Assert.That(allowed.Success, Is.True);
            Assert.That(await db.RentalRequests.CountAsync(), Is.EqualTo(1));
        }
    }
}
