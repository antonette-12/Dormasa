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
        private int _sampaguitaId;
        private int _rizalId;
        private int _lunaId;
        private int _mabiniId;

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

            var ana = new AppUser { FullName = "Ana R.", Email = "ana@dormasa.ph", PasswordHash = "h", Role = "Landlord", IsIdVerified = true };
            var pia = new AppUser { FullName = "Pia G.", Email = "pia@dormasa.ph", PasswordHash = "h", Role = "Landlord", IsIdVerified = true };
            var liza = new AppUser { FullName = "Liza M.", Email = "liza@dormasa.ph", PasswordHash = "h", Role = "Landlord", IsIdVerified = true };

            _db.Universities.Add(pup);
            _db.Users.AddRange(ana, pia, liza);
            await _db.SaveChangesAsync();

            var sampaguita = new Accommodation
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
                AvailableSlots = 3,
                TotalSlots = 12,
                DepositTerms = "1 month",
                AdvancePaymentTerms = "1 month",
                AmenitiesCsv = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Water included",
                IsActive = true
            };

            var rizal = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = pia.Id,
                Title = "Rizal Bedspace",
                AccommodationType = "Bedspace",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 3200m,
                DistanceMeters = 1100,
                Address = "Old Sta. Mesa",
                AverageRating = 3.9m,
                ReviewCount = 11,
                AvailableSlots = 5,
                TotalSlots = 10,
                DepositTerms = "2 months",
                AdvancePaymentTerms = "1 month",
                AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Shared kitchen",
                IsActive = true
            };

            var luna = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = liza.Id,
                Title = "Luna Residences",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 6500m,
                DistanceMeters = 750,
                Address = "V. Mapa St.",
                AverageRating = 4.7m,
                ReviewCount = 24,
                AvailableSlots = 2,
                TotalSlots = 6,
                DepositTerms = "2 months",
                AdvancePaymentTerms = "2 months",
                AmenitiesCsv = "Free Wi-Fi,CCTV and guard,Laundry area,Shared kitchen,Water included,Air conditioning,Parking",
                IsActive = true
            };

            var mabini = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = ana.Id,
                Title = "Mabini Bedspaces",
                AccommodationType = "Bedspace",
                DormType = "Male-only",
                RoomType = "Shared",
                MonthlyRent = 2800m,
                DistanceMeters = 400,
                Address = "Mabini St.",
                AverageRating = 4.6m,
                ReviewCount = 38,
                IsActive = true
            };

            _db.Accommodations.AddRange(sampaguita, rizal, luna, mabini);
            await _db.SaveChangesAsync();

            _sampaguitaId = sampaguita.Id;
            _rizalId = rizal.Id;
            _lunaId = luna.Id;
            _mabiniId = mabini.Id;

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
            CompareViewModel vm = await _service.GetCompareDataAsync(new[] { _sampaguitaId, _rizalId, _lunaId });

            Assert.That(vm.Items.Count, Is.EqualTo(3));

            Assert.That(vm.Items[0].Listing.Title, Is.EqualTo("Sampaguita Dorm"));
            Assert.That(vm.Items[0].IsHighestRated, Is.True);
            Assert.That(vm.Items[0].IsClosest, Is.True);
            Assert.That(vm.Items[0].IsLowestPrice, Is.False);

            Assert.That(vm.Items[1].Listing.Title, Is.EqualTo("Rizal Bedspace"));
            Assert.That(vm.Items[1].IsLowestPrice, Is.True);

            Assert.That(vm.Items[2].Listing.Title, Is.EqualTo("Luna Residences"));
            Assert.That(vm.Items[2].IsLowestPrice, Is.False);
            Assert.That(vm.Items[2].IsHighestRated, Is.False);
        }

        [Test]
        public async Task GetCompareDataAsync_CommonAmenitiesAcrossAllThree_BuildsExactHiddenSummary()
        {
            CompareViewModel vm = await _service.GetCompareDataAsync(new[] { _sampaguitaId, _rizalId, _lunaId });

            Assert.That(vm.CommonAmenities, Is.EquivalentTo(new[] { "Free Wi-Fi", "CCTV and guard" }));
            Assert.That(
                vm.HiddenAmenitiesSummary,
                Is.EqualTo("Free Wi-Fi and CCTV and guard are included in all three, so they are hidden."));
        }

        [Test]
        public async Task GetCompareDataAsync_MoreThanThreeRequestedIds_CapsAtMaxThreeInRequestedOrder()
        {
            CompareViewModel vm = await _service.GetCompareDataAsync(new[] { _lunaId, _rizalId, _sampaguitaId, _mabiniId });

            Assert.That(vm.Items.Count, Is.EqualTo(3));
            Assert.That(vm.Items[0].Listing.Id, Is.EqualTo(_lunaId));
            Assert.That(vm.Items[1].Listing.Id, Is.EqualTo(_rizalId));
            Assert.That(vm.Items[2].Listing.Id, Is.EqualTo(_sampaguitaId));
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