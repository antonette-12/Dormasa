using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Dormasa.Tests
{
    [TestFixture]
    public class AdminListingsTests
    {
        private ApplicationDbContext _db = null!;
        private AdminService _adminService = null!;
        private int _pupId;
        private int _ustId;
        private int _activeId;
        private int _draftId;
        private int _reportedId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaAdminListingsTest_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines - Sta. Mesa",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            var ust = new University
            {
                Name = "University of Santo Tomas",
                ShortName = "UST España",
                Area = "Sampaloc, Manila"
            };

            var landlord = new AppUser
            {
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                PasswordHash = "hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            _db.Universities.AddRange(pup, ust);
            _db.Users.Add(landlord);
            await _db.SaveChangesAsync();

            _pupId = pup.Id;
            _ustId = ust.Id;

            var active = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = landlord.Id,
                Title = "Studio Type Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 7500m,
                DistanceMeters = 250,
                Address = "1920 Road 5, Sta. Mesa, Manila",
                AverageRating = 4.8m,
                ReviewCount = 12,
                AvailableSlots = 2,
                TotalSlots = 4,
                ListingStatus = "Active",
                IsActive = true
            };

            var full = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = landlord.Id,
                Title = "Solo Dorm Room",
                AccommodationType = "Condo unit",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 2967m,
                DistanceMeters = 299,
                Address = "Teresa St., Sta. Mesa, Manila",
                AverageRating = 4.5m,
                ReviewCount = 8,
                AvailableSlots = 0,
                TotalSlots = 4,
                ListingStatus = "Full",
                IsActive = false
            };

            var draft = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = landlord.Id,
                Title = "Pureza Apartment Draft",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 8000m,
                DistanceMeters = 550,
                Address = "Pureza St., Sta. Mesa",
                AverageRating = 0m,
                ReviewCount = 0,
                AvailableSlots = 0,
                TotalSlots = 1,
                ListingStatus = "Draft",
                IsActive = false
            };

            var reported = new Accommodation
            {
                UniversityId = ust.Id,
                LandlordId = landlord.Id,
                Title = "Noval Student Bedspace",
                AccommodationType = "Bedspace",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 3200m,
                DistanceMeters = 400,
                Address = "P. Noval St., Sampaloc",
                AverageRating = 3.9m,
                ReviewCount = 6,
                AvailableSlots = 5,
                TotalSlots = 10,
                ListingStatus = "Active",
                IsActive = true,
                IsReported = true,
                ReportReason = "Photos mismatch",
                ReportedByName = "Malou W.",
                ReportedAt = DateTime.UtcNow.AddHours(-2)
            };

            _db.Accommodations.AddRange(active, full, draft, reported);
            await _db.SaveChangesAsync();

            _activeId = active.Id;
            _draftId = draft.Id;
            _reportedId = reported.Id;
            _adminService = new AdminService(_db);
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task GetAdminListingsAsync_DefaultAllTab_ComputesKpiCountsAndFormatsDraftLabels()
        {
            AdminListingsViewModel vm = await _adminService.GetAdminListingsAsync();

            Assert.That(vm.TotalAllCount, Is.EqualTo(4));
            Assert.That(vm.ActiveCount, Is.EqualTo(1));
            Assert.That(vm.FullCount, Is.EqualTo(1));
            Assert.That(vm.DraftCount, Is.EqualTo(1));
            Assert.That(vm.ReportedCount, Is.EqualTo(1));

            AdminListingItemViewModel draftRow = vm.Items.First(i => i.Title == "Pureza Apartment Draft");
            Assert.That(draftRow.SlotsLabel, Is.EqualTo("Not set"));
            Assert.That(draftRow.RatingLabel, Is.EqualTo("No reviews"));
        }

        [Test]
        public async Task GetAdminListingsAsync_FilterByStatusUniversityTypeAndSearch_ReturnsMatchingRowsOnly()
        {
            AdminListingsViewModel reportedOnly = await _adminService.GetAdminListingsAsync(
                status: "Reported",
                universityId: _ustId,
                accommodationType: "Bedspace",
                searchQuery: "Noval");

            Assert.That(reportedOnly.Items.Count, Is.EqualTo(1));
            Assert.That(reportedOnly.Items[0].Id, Is.EqualTo(_reportedId));
            Assert.That(reportedOnly.Items[0].EffectiveStatus, Is.EqualTo("Reported"));
            Assert.That(reportedOnly.TotalAllCount, Is.EqualTo(4));
        }

        [Test]
        public async Task TogglePauseListingAsync_PausesActiveResumesPausedAndRejectsDraft()
        {
            var (draftOk, _) = await _adminService.TogglePauseListingAsync(_draftId);
            Assert.That(draftOk, Is.False);

            var (pauseOk, _) = await _adminService.TogglePauseListingAsync(_activeId);
            Assert.That(pauseOk, Is.True);

            Accommodation paused = await _db.Accommodations.FirstAsync(a => a.Id == _activeId);
            Assert.That(paused.ListingStatus, Is.EqualTo("Paused"));
            Assert.That(paused.IsActive, Is.False);

            var (resumeOk, _) = await _adminService.TogglePauseListingAsync(_activeId);
            Assert.That(resumeOk, Is.True);

            Accommodation resumed = await _db.Accommodations.FirstAsync(a => a.Id == _activeId);
            Assert.That(resumed.ListingStatus, Is.EqualTo("Active"));
            Assert.That(resumed.IsActive, Is.True);
        }

        [Test]
        public async Task ResolveListingReportAsync_PauseDecision_ClearsReportFlagAndHidesListing()
        {
            var (ok, _) = await _adminService.ResolveListingReportAsync(_reportedId, "Pause");

            Assert.That(ok, Is.True);

            Accommodation updated = await _db.Accommodations.FirstAsync(a => a.Id == _reportedId);
            Assert.That(updated.IsReported, Is.False);
            Assert.That(updated.ListingStatus, Is.EqualTo("Paused"));
            Assert.That(updated.IsActive, Is.False);
        }
    }
}
