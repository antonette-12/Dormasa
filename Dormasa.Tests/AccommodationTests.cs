using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class AccommodationTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static async Task<(University Campus, AppUser Landlord)> SeedSampleListingsAsync(ApplicationDbContext db)
        {
            var landlord = new AppUser
            {
                FullName = "Magtanggol Gatdula",
                Email = "magtanggol.gatdula@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            db.Users.Add(landlord);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            db.Accommodations.AddRange(
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Sta. Mesa Bedspace",
                    AccommodationType = "Bedspace",
                    DormType = "Male-only",
                    RoomType = "Shared",
                    MonthlyRent = 2800m,
                    DistanceMeters = 400,
                    Address = "Mabini St.",
                    AverageRating = 4.6m,
                    ReviewCount = 10,
                    IsTopRated = true
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Teresa Condo Unit",
                    AccommodationType = "Condo unit",
                    DormType = "Female-only",
                    RoomType = "Shared",
                    MonthlyRent = 4500m,
                    DistanceMeters = 250,
                    Address = "Teresa St.",
                    AverageRating = 4.8m,
                    ReviewCount = 12,
                    IsTopRated = true
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Pureza Apartment",
                    AccommodationType = "Apartment",
                    DormType = "Co-ed",
                    RoomType = "Private",
                    MonthlyRent = 8000m,
                    DistanceMeters = 600,
                    Address = "Pureza St.",
                    AverageRating = 4.4m,
                    ReviewCount = 8
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Altura Bedspace",
                    AccommodationType = "Bedspace",
                    DormType = "Female-only",
                    RoomType = "Shared",
                    MonthlyRent = 3200m,
                    DistanceMeters = 1100,
                    Address = "Altura St.",
                    AverageRating = 3.9m,
                    ReviewCount = 5
                });

            await db.SaveChangesAsync();
            return (pup, landlord);
        }

        [Test]
        public void FormattedDistance_MetersAndKilometers_FormatsCorrectly()
        {
            var nearListing = new Accommodation { DistanceMeters = 400 };
            var farListing = new Accommodation { DistanceMeters = 1100 };

            Assert.That(nearListing.FormattedDistance, Is.EqualTo("400 m"));
            Assert.That(farListing.FormattedDistance, Is.EqualTo("1.1 km"));
        }

        [Test]
        public async Task GetBrowseDataAsync_FiltersByTypeBudgetAndRating_ReturnsMatchingListings()
        {
            using var db = CreateInMemoryContext();
            var (pup, _) = await SeedSampleListingsAsync(db);
            var service = new AccommodationService(db);

            var filter = new BrowseViewModel
            {
                UniversityId = pup.Id,
                Types = new List<string> { "Condo unit", "Bedspace" },
                MinBudget = 2000m,
                MaxBudget = 6000m,
                MinRating = 4.0m
            };

            BrowseViewModel result = await service.GetBrowseDataAsync(filter);

            Assert.That(result.Listings.Count, Is.EqualTo(2));
            Assert.That(result.Listings.Select(l => l.Title), Is.EquivalentTo(new[] { "Sta. Mesa Bedspace", "Teresa Condo Unit" }));
        }

        [Test]
        public async Task GetBrowseDataAsync_SortByPriceAsc_OrdersLowestToHighest()
        {
            using var db = CreateInMemoryContext();
            var (pup, _) = await SeedSampleListingsAsync(db);
            var service = new AccommodationService(db);

            var filter = new BrowseViewModel
            {
                UniversityId = pup.Id,
                SortBy = "PriceAsc"
            };

            BrowseViewModel result = await service.GetBrowseDataAsync(filter);

            Assert.That(result.Listings.First().MonthlyRent, Is.EqualTo(2800m));
            Assert.That(result.Listings.Last().MonthlyRent, Is.EqualTo(8000m));
        }

        [Test]
        public async Task ToggleSaveAsync_SaveAndUnsaveListing_TogglesBookmarkState()
        {
            using var db = CreateInMemoryContext();
            var (_, landlord) = await SeedSampleListingsAsync(db);
            Accommodation listing = await db.Accommodations.FirstAsync();
            var service = new AccommodationService(db);

            bool savedFirstTime = await service.ToggleSaveAsync(landlord.Id, listing.Id);
            bool savedSecondTime = await service.ToggleSaveAsync(landlord.Id, listing.Id);

            Assert.That(savedFirstTime, Is.True);
            Assert.That(savedSecondTime, Is.False);
            Assert.That(await db.SavedListings.CountAsync(), Is.EqualTo(0));
        }
    }
}