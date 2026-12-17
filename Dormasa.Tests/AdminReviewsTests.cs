using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Dormasa.Tests
{
    [TestFixture]
    public class AdminReviewsTests
    {
        private ApplicationDbContext _db = null!;
        private AdminService _adminService = null!;
        private AccommodationService _accommodationService = null!;
        private int _rizalId;
        private int _reportedReviewId;
        private int _removedReviewId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaAdminReviewsTest_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);

            var campus = new University
            {
                Name = "Polytechnic University of the Philippines - Sta. Mesa",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            var landlord = new AppUser
            {
                FullName = "Pia Gomez",
                Email = "pia.g@dormasa.ph",
                PasswordHash = "hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            _db.Universities.Add(campus);
            _db.Users.Add(landlord);
            await _db.SaveChangesAsync();

            var rizal = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Rizal Bedspace",
                AccommodationType = "Bedspace",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 3200m,
                DistanceMeters = 400,
                Address = "Old Sta. Mesa",
                AverageRating = 3.0m,
                ReviewCount = 2,
                AvailableSlots = 5,
                TotalSlots = 10,
                ListingStatus = "Active",
                IsActive = true
            };

            _db.Accommodations.Add(rizal);
            await _db.SaveChangesAsync();
            _rizalId = rizal.Id;

            DateTime now = DateTime.UtcNow;
            DateTime thisMonthStart = new DateTime(now.Year, now.Month, 1, 10, 0, 0, DateTimeKind.Utc);

            var published = new TenantReview
            {
                AccommodationId = rizal.Id,
                ReviewerName = "Maria S.",
                StayPeriod = "Stayed Aug 2025 – Jun 2026",
                ReviewMonthLabel = "Jul 2026",
                Rating = 5,
                Comment = "Quiet at night and the owner fixes problems quickly.",
                ModerationStatus = "Published",
                CreatedAt = now.AddDays(-10)
            };

            var reported = new TenantReview
            {
                AccommodationId = rizal.Id,
                ReviewerName = "Carla D.",
                StayPeriod = "Stayed Aug 2024 – Jun 2025",
                ReviewMonthLabel = "Dec 12",
                Rating = 1,
                Comment = "Avoid this place. The landlord Pia G. is a scammer and her number is 0917 000 0000.",
                ModerationStatus = "Reported",
                ReportSummary = "Reported by the landlord: contains personal information and a serious accusation.",
                CreatedAt = now.AddDays(-2)
            };

            var removedThisMonth = new TenantReview
            {
                AccommodationId = rizal.Id,
                ReviewerName = "Ken A.",
                StayPeriod = "Stayed Jan 2025 – Jun 2025",
                ReviewMonthLabel = "Dec 1",
                Rating = 1,
                Comment = "Terrible. Text me to get a better deal.",
                ModerationStatus = "Removed",
                RemovalReason = "Spam, promotion, or solicitation",
                RemovedAt = thisMonthStart,
                CreatedAt = thisMonthStart.AddHours(-2)
            };

            _db.TenantReviews.AddRange(published, reported, removedThisMonth);
            await _db.SaveChangesAsync();

            _reportedReviewId = reported.Id;
            _removedReviewId = removedThisMonth.Id;
            _adminService = new AdminService(_db);
            _accommodationService = new AccommodationService(_db);
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task GetAdminReviewsAsync_ComputesKpisAndFiltersReportedAndRemovedTabs()
        {
            AdminReviewsViewModel allVm = await _adminService.GetAdminReviewsAsync("All");
            AdminReviewsViewModel reportedVm = await _adminService.GetAdminReviewsAsync("Reported");
            AdminReviewsViewModel removedVm = await _adminService.GetAdminReviewsAsync("Removed");

            Assert.That(allVm.TotalReviewsCount, Is.EqualTo(3));
            Assert.That(allVm.AverageRating, Is.EqualTo(3.0m));
            Assert.That(allVm.ReportedCount, Is.EqualTo(1));
            Assert.That(allVm.RemovedThisMonthCount, Is.EqualTo(1));

            Assert.That(reportedVm.Items.Count, Is.EqualTo(1));
            Assert.That(reportedVm.Items[0].ReviewerName, Is.EqualTo("Carla D."));

            Assert.That(removedVm.Items.Count, Is.EqualTo(1));
            Assert.That(removedVm.Items[0].ReviewerName, Is.EqualTo("Ken A."));
        }

        [Test]
        public async Task KeepReviewAsync_ReportedReview_MarksPublishedAndClearsReportAlert()
        {
            var (ok, _) = await _adminService.KeepReviewAsync(_reportedReviewId);

            Assert.That(ok, Is.True);

            TenantReview updated = await _db.TenantReviews.FirstAsync(r => r.Id == _reportedReviewId);
            Assert.That(updated.ModerationStatus, Is.EqualTo("Published"));
            Assert.That(updated.ReportSummary, Is.Null);
        }

        [Test]
        public async Task RemoveReviewAsync_RequiresReasonHidesFromListingDetailsAndUpdatesAverageRating()
        {
            var (missingReasonOk, _) = await _adminService.RemoveReviewAsync(_reportedReviewId, "");
            Assert.That(missingReasonOk, Is.False);

            var (removeOk, _) = await _adminService.RemoveReviewAsync(
                _reportedReviewId,
                reason: "Personal information or phone numbers",
                note: "Please remove personal mobile numbers before reposting.");

            Assert.That(removeOk, Is.True);

            Accommodation updatedListing = await _db.Accommodations.FirstAsync(a => a.Id == _rizalId);
            Assert.That(updatedListing.ReviewCount, Is.EqualTo(1));
            Assert.That(updatedListing.AverageRating, Is.EqualTo(5.0m));

            ListingDetailsViewModel? details = await _accommodationService.GetListingDetailsAsync(_rizalId);
            Assert.That(details, Is.Not.Null);
            Assert.That(details!.Reviews.Any(r => r.Id == _reportedReviewId), Is.False);
            Assert.That(details.Reviews.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task RestoreReviewAsync_RemovedReview_RestoresToPublishedAndRecalculatesAverage()
        {
            var (ok, _) = await _adminService.RestoreReviewAsync(_removedReviewId);

            Assert.That(ok, Is.True);

            TenantReview restored = await _db.TenantReviews.FirstAsync(r => r.Id == _removedReviewId);
            Accommodation updatedListing = await _db.Accommodations.FirstAsync(a => a.Id == _rizalId);

            Assert.That(restored.ModerationStatus, Is.EqualTo("Published"));
            Assert.That(restored.RemovedAt, Is.Null);
            Assert.That(updatedListing.ReviewCount, Is.EqualTo(3));
            Assert.That(updatedListing.AverageRating, Is.EqualTo(2.3m));
        }
    }
}