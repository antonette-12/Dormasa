using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class AdminVerificationTests
    {
        private ApplicationDbContext _db = null!;
        private AdminService _adminService = null!;
        private int _pendingStudentVerificationId;
        private int _pendingLandlordVerificationId;
        private int _pendingStudentUserId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaAdminQueueTest_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);

            DateTime now = DateTime.UtcNow;

            var juan = new AppUser
            {
                FullName = "Juan Diaz",
                Email = "juan.d@school.edu",
                MobileNumber = "0917 234 5678",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = false
            };

            var carlo = new AppUser
            {
                FullName = "Carlo Mendoza",
                Email = "carlo@email.com",
                MobileNumber = "0917 123 4567",
                PasswordHash = "hash",
                Role = "Landlord",
                IsIdVerified = false
            };

            var bea = new AppUser
            {
                FullName = "Bea Soriano",
                Email = "bea.s@school.edu",
                MobileNumber = "0918 345 6789",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = false
            };

            var sofiaApproved = new AppUser
            {
                FullName = "Sofia Reyes",
                Email = "sofia.r@school.edu",
                MobileNumber = "0917 555 0199",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = true
            };

            var dinoRejected = new AppUser
            {
                FullName = "Dino Ramos",
                Email = "dino.r@school.edu",
                MobileNumber = "0917 777 1234",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = false
            };

            _db.Users.AddRange(juan, carlo, bea, sofiaApproved, dinoRejected);
            await _db.SaveChangesAsync();

            _pendingStudentUserId = juan.Id;

            var v1 = new IdVerification
            {
                UserId = juan.Id,
                IdType = "Driver's license",
                FrontFilePath = "seed/juan-front.jpg",
                BackFilePath = "seed/juan-back.jpg",
                SelfieFilePath = "seed/juan-selfie.jpg",
                Status = "Pending",
                SubmittedAt = now.AddHours(-2)
            };

            var v2 = new IdVerification
            {
                UserId = carlo.Id,
                IdType = "Passport",
                FrontFilePath = "seed/carlo-front.jpg",
                BackFilePath = "seed/carlo-back.jpg",
                SelfieFilePath = "seed/carlo-selfie.jpg",
                Status = "Pending",
                SubmittedAt = now.AddHours(-5)
            };

            var v3 = new IdVerification
            {
                UserId = bea.Id,
                IdType = "PhilSys National ID",
                FrontFilePath = "seed/bea-front.jpg",
                BackFilePath = "seed/bea-back.jpg",
                SelfieFilePath = "seed/bea-selfie.jpg",
                Status = "Pending",
                IsResubmitted = true,
                SubmittedAt = now.AddHours(-26)
            };

            var approvedToday = new IdVerification
            {
                UserId = sofiaApproved.Id,
                IdType = "PhilSys National ID",
                FrontFilePath = "seed/sofia-front.jpg",
                BackFilePath = "seed/sofia-back.jpg",
                SelfieFilePath = "seed/sofia-selfie.jpg",
                Status = "Approved",
                SubmittedAt = now.AddHours(-6),
                ReviewedAt = now
            };

            var rejectedToday = new IdVerification
            {
                UserId = dinoRejected.Id,
                IdType = "UMID",
                FrontFilePath = "seed/dino-front.jpg",
                BackFilePath = "seed/dino-back.jpg",
                SelfieFilePath = "seed/dino-selfie.jpg",
                Status = "Rejected",
                SubmittedAt = now.AddHours(-7),
                ReviewedAt = now,
                RejectionReason = "Blurry ID photo."
            };

            _db.IdVerifications.AddRange(v1, v2, v3, approvedToday, rejectedToday);
            await _db.SaveChangesAsync();

            _pendingStudentVerificationId = v1.Id;
            _pendingLandlordVerificationId = v2.Id;
            _adminService = new AdminService(_db);
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task GetVerificationQueueAsync_DefaultPendingTab_ReturnsPendingItemsAndKpiCounts()
        {
            AdminVerificationQueueViewModel result = await _adminService.GetVerificationQueueAsync();

            Assert.That(result.PendingCount, Is.EqualTo(3));
            Assert.That(result.ApprovedTodayCount, Is.EqualTo(1));
            Assert.That(result.RejectedTodayCount, Is.EqualTo(1));
            Assert.That(result.Items.Count, Is.EqualTo(3));
            Assert.That(result.Items[0].ApplicantShortName, Is.EqualTo("Juan D."));
            Assert.That(result.Items[2].IsResubmitted, Is.True);
        }

        [Test]
        public async Task GetVerificationQueueAsync_RoleAndSearchFilters_FiltersMatchingApplicantsOnly()
        {
            AdminVerificationQueueViewModel landlordOnly = await _adminService.GetVerificationQueueAsync(
                status: "Pending",
                role: "Landlord",
                searchQuery: "Carlo");

            Assert.That(landlordOnly.Items.Count, Is.EqualTo(1));
            Assert.That(landlordOnly.Items[0].VerificationId, Is.EqualTo(_pendingLandlordVerificationId));
            Assert.That(landlordOnly.Items[0].Role, Is.EqualTo("Landlord"));
        }

        [Test]
        public async Task GetVerificationDetailAsync_ValidId_ReturnsCompleteApplicantMetadata()
        {
            AdminReviewVerificationViewModel? detail = await _adminService.GetVerificationDetailAsync(_pendingLandlordVerificationId);

            Assert.That(detail, Is.Not.Null);
            Assert.That(detail!.ApplicantShortName, Is.EqualTo("Carlo M."));
            Assert.That(detail.ApplicantFullName, Is.EqualTo("Carlo Mendoza"));
            Assert.That(detail.Email, Is.EqualTo("carlo@email.com"));
            Assert.That(detail.MobileNumber, Is.EqualTo("0917 123 4567"));
            Assert.That(detail.IdType, Is.EqualTo("Passport"));
            Assert.That(detail.Role, Is.EqualTo("Landlord"));
        }

        [Test]
        public async Task ApproveVerificationAsync_IncompleteChecks_ReturnsFailureAndKeepsPending()
        {
            var (success, message) = await _adminService.ApproveVerificationAsync(_pendingStudentVerificationId, allChecksConfirmed: false);

            Assert.That(success, Is.False);
            Assert.That(message, Does.Contain("Complete all four checks"));

            IdVerification unchanged = await _db.IdVerifications.FirstAsync(v => v.Id == _pendingStudentVerificationId);
            Assert.That(unchanged.Status, Is.EqualTo("Pending"));
        }

        [Test]
        public async Task ApproveVerificationAsync_ValidPendingRequest_MarksApprovedAndVerifiesUser()
        {
            var (success, _) = await _adminService.ApproveVerificationAsync(_pendingStudentVerificationId, allChecksConfirmed: true);

            Assert.That(success, Is.True);

            IdVerification updatedVerification = await _db.IdVerifications.FirstAsync(v => v.Id == _pendingStudentVerificationId);
            AppUser updatedUser = await _db.Users.FirstAsync(u => u.Id == _pendingStudentUserId);

            Assert.That(updatedVerification.Status, Is.EqualTo("Approved"));
            Assert.That(updatedVerification.ReviewedAt, Is.Not.Null);
            Assert.That(updatedUser.IsIdVerified, Is.True);
        }

        [Test]
        public async Task RejectVerificationAsync_ReasonAndOptionalNote_CombinesReasonAndKeepsUserUnverified()
        {
            var (success, _) = await _adminService.RejectVerificationAsync(
                _pendingStudentVerificationId,
                reason: "ID photo is blurry or unreadable",
                note: "Please retake in bright lighting.");

            Assert.That(success, Is.True);

            IdVerification updatedVerification = await _db.IdVerifications.FirstAsync(v => v.Id == _pendingStudentVerificationId);
            AppUser updatedUser = await _db.Users.FirstAsync(u => u.Id == _pendingStudentUserId);

            Assert.That(updatedVerification.Status, Is.EqualTo("Rejected"));
            Assert.That(updatedVerification.RejectionReason, Is.EqualTo("ID photo is blurry or unreadable — Please retake in bright lighting."));
            Assert.That(updatedUser.IsIdVerified, Is.False);
        }

        [Test]
        public void FormatRelativeTime_VariousOffsets_ReturnsExpectedQueueLabels()
        {
            DateTime now = new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc);

            Assert.That(AdminService.FormatRelativeTime(now.AddHours(-2), now), Is.EqualTo("2 hours ago"));
            Assert.That(AdminService.FormatRelativeTime(now.AddHours(-5), now), Is.EqualTo("5 hours ago"));
            Assert.That(AdminService.FormatRelativeTime(now.AddHours(-26), now), Is.EqualTo("Yesterday"));
            Assert.That(AdminService.FormatRelativeTime(now.AddHours(-50), now), Is.EqualTo("2 days ago"));
        }
    }
}