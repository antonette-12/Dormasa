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

            var kyuzhel = new AppUser
            {
                FullName = "Kyuzhel Manginday",
                Email = "kyuzhel.manginday@gmail.com",
                MobileNumber = "0917 910 6601",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = false
            };

            var dominador = new AppUser
            {
                FullName = "Dominador Dimagiba",
                Email = "dominador.dimagiba@gmail.com",
                MobileNumber = "0918 520 2202",
                PasswordHash = "hash",
                Role = "Landlord",
                IsIdVerified = false
            };

            var malou = new AppUser
            {
                FullName = "Malou Wang",
                Email = "malou.wang@gmail.com",
                MobileNumber = "0918 920 6602",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = false
            };

            var frettyApproved = new AppUser
            {
                FullName = "Fretty Mae Domingo",
                Email = "frettymae.domingo@gmail.com",
                MobileNumber = "0921 950 6605",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = true
            };

            var keanuRejected = new AppUser
            {
                FullName = "Keanu Reeves",
                Email = "keanu.reeves@gmail.com",
                MobileNumber = "0919 930 6603",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = false
            };

            _db.Users.AddRange(kyuzhel, dominador, malou, frettyApproved, keanuRejected);
            await _db.SaveChangesAsync();

            _pendingStudentUserId = kyuzhel.Id;

            var v1 = new IdVerification
            {
                UserId = kyuzhel.Id,
                IdType = "PhilSys National ID",
                FrontFilePath = "verified/kyuzhel-front.jpg",
                BackFilePath = "verified/kyuzhel-back.jpg",
                SelfieFilePath = "verified/kyuzhel-selfie.jpg",
                Status = "Pending",
                SubmittedAt = now.AddHours(-2)
            };

            var v2 = new IdVerification
            {
                UserId = dominador.Id,
                IdType = "Driver's license",
                FrontFilePath = "verified/dominador-front.jpg",
                BackFilePath = "verified/dominador-back.jpg",
                SelfieFilePath = "verified/dominador-selfie.jpg",
                Status = "Pending",
                SubmittedAt = now.AddHours(-5)
            };

            var v3 = new IdVerification
            {
                UserId = malou.Id,
                IdType = "Passport",
                FrontFilePath = "verified/malou-front.jpg",
                BackFilePath = "verified/malou-back.jpg",
                SelfieFilePath = "verified/malou-selfie.jpg",
                Status = "Pending",
                IsResubmitted = true,
                SubmittedAt = now.AddHours(-26)
            };

            var approvedToday = new IdVerification
            {
                UserId = frettyApproved.Id,
                IdType = "Postal ID",
                FrontFilePath = "verified/fretty-front.jpg",
                BackFilePath = "verified/fretty-back.jpg",
                SelfieFilePath = "verified/fretty-selfie.jpg",
                Status = "Approved",
                SubmittedAt = now.AddHours(-6),
                ReviewedAt = now
            };

            var rejectedToday = new IdVerification
            {
                UserId = keanuRejected.Id,
                IdType = "Driver's license",
                FrontFilePath = "verified/keanu-front.jpg",
                BackFilePath = "verified/keanu-back.jpg",
                SelfieFilePath = "verified/keanu-selfie.jpg",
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
            Assert.That(result.Items[0].ApplicantShortName, Is.EqualTo("Kyuzhel M."));
            Assert.That(result.Items[2].IsResubmitted, Is.True);
        }

        [Test]
        public async Task GetVerificationQueueAsync_RoleAndSearchFilters_FiltersMatchingApplicantsOnly()
        {
            AdminVerificationQueueViewModel landlordOnly = await _adminService.GetVerificationQueueAsync(
                status: "Pending",
                role: "Landlord",
                searchQuery: "Dominador");

            Assert.That(landlordOnly.Items.Count, Is.EqualTo(1));
            Assert.That(landlordOnly.Items[0].VerificationId, Is.EqualTo(_pendingLandlordVerificationId));
            Assert.That(landlordOnly.Items[0].Role, Is.EqualTo("Landlord"));
        }

        [Test]
        public async Task GetVerificationDetailAsync_ValidId_ReturnsCompleteApplicantMetadata()
        {
            AdminReviewVerificationViewModel? detail = await _adminService.GetVerificationDetailAsync(_pendingLandlordVerificationId);

            Assert.That(detail, Is.Not.Null);
            Assert.That(detail!.ApplicantShortName, Is.EqualTo("Dominador D."));
            Assert.That(detail.ApplicantFullName, Is.EqualTo("Dominador Dimagiba"));
            Assert.That(detail.Email, Is.EqualTo("dominador.dimagiba@gmail.com"));
            Assert.That(detail.MobileNumber, Is.EqualTo("0918 520 2202"));
            Assert.That(detail.IdType, Is.EqualTo("Driver's license"));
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
