using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class CompareTests
    {
        private ApplicationDbContext _db = null!;
        private AccommodationService _service = null!;
        private int _firstId;
        private int _secondId;
        private int _thirdId;
        private int _fourthId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaCompareTest_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines - Sta. Mesa",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            var jhunalyn = new AppUser { FullName = "Jhunalyn Batumbakal", Email = "jhunalyn.batumbakal@gmail.com", PasswordHash = "h", Role = "Landlord", IsIdVerified = true };
            var nashty = new AppUser { FullName = "Nashty Ann", Email = "nashty.ann@gmail.com", PasswordHash = "h", Role = "Landlord", IsIdVerified = true };
            var lucio = new AppUser { FullName = "Lucio Margallo", Email = "lucio.margallo@gmail.com", PasswordHash = "h", Role = "Landlord", IsIdVerified = true };

            _db.Universities.Add(pup);
            _db.Users.AddRange(jhunalyn, nashty, lucio);
            await _db.SaveChangesAsync();

            var first = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = jhunalyn.Id,
                Title = "Silk Residences Shared Dorm",
                AccommodationType = "Condo unit",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 4250m,
                DistanceMeters = 250,
                Address = "Santol Ext., Sta. Mesa",
                AverageRating = 4.8m,
                ReviewCount = 15,
                AvailableSlots = 3,
                TotalSlots = 8,
                DepositTerms = "1 month",
                AdvancePaymentTerms = "1 month",
                AmenitiesCsv = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Water included",
                IsActive = true
            };

            var second = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = nashty.Id,
                Title = "Solo Dorm Room",
                AccommodationType = "Bedspace",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 2967m,
                DistanceMeters = 1100,
                Address = "Old Sta. Mesa",
                AverageRating = 3.9m,
                ReviewCount = 6,
                AvailableSlots = 5,
                TotalSlots = 10,
                DepositTerms = "2 months",
                AdvancePaymentTerms = "1 month",
                AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Shared kitchen",
                IsActive = true
            };

            var third = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = lucio.Id,
                Title = "Studio Type Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 7500m,
                DistanceMeters = 691,
                Address = "1920 Road 5, Sta. Mesa",
                AverageRating = 4.7m,
                ReviewCount = 12,
                AvailableSlots = 2,
                TotalSlots = 6,
                DepositTerms = "1 month",
                AdvancePaymentTerms = "1 month",
                AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Laundry area,Shared kitchen,Water included,Air conditioning,Parking",
                IsActive = true
            };

            var fourth = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = jhunalyn.Id,
                Title = "Pureza Student Bedspace",
                AccommodationType = "Bedspace",
                DormType = "Male-only",
                RoomType = "Shared",
                MonthlyRent = 2800m,
                DistanceMeters = 400,
                Address = "Pureza St.",
                AverageRating = 4.6m,
                ReviewCount = 9,
                IsActive = true
            };

            _db.Accommodations.AddRange(first, second, third, fourth);
            await _db.SaveChangesAsync();

            _firstId = first.Id;
            _secondId = second.Id;
            _thirdId = third.Id;
            _fourthId = fourth.Id;

            _service = new AccommodationService(_db);
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task GetCompareDataAsync_ThreePlaces_AssignsLowestPriceHighestRatedAndClosestBadges()
        {
            CompareViewModel vm = await _service.GetCompareDataAsync(new[] { _firstId, _secondId, _thirdId });

            Assert.That(vm.Items.Count, Is.EqualTo(3));

            Assert.That(vm.Items[0].Listing.Title, Is.EqualTo("Silk Residences Shared Dorm"));
            Assert.That(vm.Items[0].IsHighestRated, Is.True);
            Assert.That(vm.Items[0].IsClosest, Is.True);
            Assert.That(vm.Items[0].IsLowestPrice, Is.False);

            Assert.That(vm.Items[1].Listing.Title, Is.EqualTo("Solo Dorm Room"));
            Assert.That(vm.Items[1].IsLowestPrice, Is.True);

            Assert.That(vm.Items[2].Listing.Title, Is.EqualTo("Studio Type Apartment"));
            Assert.That(vm.Items[2].IsLowestPrice, Is.False);
            Assert.That(vm.Items[2].IsHighestRated, Is.False);
        }

        [Test]
        public async Task GetCompareDataAsync_CommonAmenitiesAcrossAllThree_BuildsExactHiddenSummary()
        {
            CompareViewModel vm = await _service.GetCompareDataAsync(new[] { _firstId, _secondId, _thirdId });

            Assert.That(vm.CommonAmenities, Is.EquivalentTo(new[] { "Free Wi-Fi", "CCTV and guard" }));
            Assert.That(
                vm.HiddenAmenitiesSummary,
                Is.EqualTo("Free Wi-Fi and CCTV and guard are included in all three, so they are hidden."));
        }

        [Test]
        public async Task GetCompareDataAsync_MoreThanThreeRequestedIds_CapsAtMaxThreeInRequestedOrder()
        {
            CompareViewModel vm = await _service.GetCompareDataAsync(new[] { _thirdId, _secondId, _firstId, _fourthId });

            Assert.That(vm.Items.Count, Is.EqualTo(3));
            Assert.That(vm.Items[0].Listing.Id, Is.EqualTo(_thirdId));
            Assert.That(vm.Items[1].Listing.Id, Is.EqualTo(_secondId));
            Assert.That(vm.Items[2].Listing.Id, Is.EqualTo(_firstId));
        }

        [Test]
        public async Task GetCompareDataAsync_EmptyExplicitSelection_ReturnsEmptyItemsWithoutDefaults()
        {
            CompareViewModel vm = await _service.GetCompareDataAsync(
                Array.Empty<int>(),
                showOnlyDifferences: true,
                useDefaultWhenNull: false);

            Assert.That(vm.Items, Is.Empty);
        }
    }
}
