using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Dormasa.Tests
{
    [TestFixture]
    public class AdminUsersTests
    {
        private ApplicationDbContext _db = null!;
        private AdminService _adminService = null!;
        private AuthService _authService = null!;
        private int _landlordId;
        private int _listingId;
        private int _suspendedStudentId;
        private int _adminId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaAdminUsersTest_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);
            _authService = new AuthService(_db);
            _adminService = new AdminService(_db);

            string passHash = _authService.HashPassword("Dormasa@123");

            var campus = new University
            {
                Name = "Polytechnic University of the Philippines - Sta. Mesa",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            var admin = new AppUser
            {
                FullName = "Admin Dormasa",
                Email = "admin@dormasa.ph",
                PasswordHash = passHash,
                Role = "Admin",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var student = new AppUser
            {
                FullName = "Antonette Reyes",
                Email = "reyesantonette556@gmail.com",
                PasswordHash = passHash,
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var landlord = new AppUser
            {
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                PasswordHash = passHash,
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var pendingStudent = new AppUser
            {
                FullName = "Kyuzhel Manginday",
                Email = "kyuzhel.manginday@gmail.com",
                PasswordHash = passHash,
                Role = "Student",
                IsIdVerified = false,
                AccountStatus = "Active"
            };

            var suspendedStudent = new AppUser
            {
                FullName = "Keanu Reeves",
                Email = "keanu.reeves@gmail.com",
                PasswordHash = passHash,
                Role = "Student",
                IsIdVerified = true,
                ReportsAgainstCount = 2,
                AccountStatus = "Suspended",
                SuspensionReason = "Repeated community or review rule violations"
            };

            _db.Universities.Add(campus);
            _db.Users.AddRange(admin, student, landlord, pendingStudent, suspendedStudent);
            await _db.SaveChangesAsync();

            _adminId = admin.Id;
            _landlordId = landlord.Id;
            _suspendedStudentId = suspendedStudent.Id;

            _db.IdVerifications.Add(new IdVerification
            {
                UserId = pendingStudent.Id,
                IdType = "PhilSys National ID",
                FrontFilePath = "verified/f.jpg",
                BackFilePath = "verified/b.jpg",
                SelfieFilePath = "verified/s.jpg",
                Status = "Pending",
                IsResubmitted = true,
                SubmittedAt = DateTime.UtcNow.AddHours(-3)
            });

            var activeListing = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Studio Type Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 7500m,
                DistanceMeters = 250,
                Address = "1920 Road 5, Sta. Mesa, Manila",
                AvailableSlots = 2,
                TotalSlots = 4,
                ListingStatus = "Active",
                IsActive = true
            };

            _db.Accommodations.Add(activeListing);
            await _db.SaveChangesAsync();
            _listingId = activeListing.Id;
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task GetAdminUsersAsync_ExcludesAdminsAndComputesKpiAndActivityLabels()
        {
            AdminUsersViewModel vm = await _adminService.GetAdminUsersAsync("All");

            Assert.That(vm.TotalUsersCount, Is.EqualTo(4));
            Assert.That(vm.StudentsCount, Is.EqualTo(2));
            Assert.That(vm.LandlordsCount, Is.EqualTo(1));
            Assert.That(vm.SuspendedCount, Is.EqualTo(1));
            Assert.That(vm.VerifiedCount, Is.EqualTo(3));

            AdminUserRowViewModel landlordRow = vm.Items.First(i => i.Email == "jhunalyn.batumbakal@gmail.com");
            AdminUserRowViewModel pendingRow = vm.Items.First(i => i.Email == "kyuzhel.manginday@gmail.com");
            AdminUserRowViewModel suspendedRow = vm.Items.First(i => i.Email == "keanu.reeves@gmail.com");

            Assert.That(landlordRow.ActivityLabel, Is.EqualTo("1 listing"));
            Assert.That(pendingRow.VerificationStatus, Is.EqualTo("Pending"));
            Assert.That(pendingRow.ActivityLabel, Is.EqualTo("Resubmitted ID"));
            Assert.That(suspendedRow.ActivityLabel, Is.EqualTo("2 reports against them"));
        }

        [Test]
        public async Task GetAdminUsersAsync_FiltersByVerificationAndEmailSearch()
        {
            AdminUsersViewModel pendingOnly = await _adminService.GetAdminUsersAsync(
                tab: "Students",
                verification: "Pending",
                searchQuery: "kyuzhel.manginday@gmail.com");

            Assert.That(pendingOnly.Items.Count, Is.EqualTo(1));
            Assert.That(pendingOnly.Items[0].ShortName, Is.EqualTo("Kyuzhel M."));
        }

        [Test]
        public async Task SuspendUserAsync_RequiresReasonBlocksLoginAndPausesLandlordListings()
        {
            var (noReasonOk, _) = await _adminService.SuspendUserAsync(_landlordId, "");
            Assert.That(noReasonOk, Is.False);

            var (adminBlockOk, _) = await _adminService.SuspendUserAsync(_adminId, "Spam or unauthorized commercial activity");
            Assert.That(adminBlockOk, Is.False);

            var (suspendOk, _) = await _adminService.SuspendUserAsync(
                _landlordId,
                reason: "Fraudulent listing, scam, or misrepresentation",
                internalNote: "Pending document check.");

            Assert.That(suspendOk, Is.True);

            AppUser? loginAttempt = await _authService.AuthenticateAsync("jhunalyn.batumbakal@gmail.com", "Dormasa@123");
            Assert.That(loginAttempt, Is.Null);

            Accommodation pausedListing = await _db.Accommodations.FirstAsync(a => a.Id == _listingId);
            Assert.That(pausedListing.ListingStatus, Is.EqualTo("Paused"));
            Assert.That(pausedListing.IsActive, Is.False);
        }

        [Test]
        public async Task RestoreUserAsync_SuspendedAccount_RestoresLoginAccessAndResumesPausedListings()
        {
            await _adminService.SuspendUserAsync(_landlordId, "Repeated community or review rule violations");

            var (restoreOk, _) = await _adminService.RestoreUserAsync(_landlordId);
            Assert.That(restoreOk, Is.True);

            AppUser? loginAfterRestore = await _authService.AuthenticateAsync("jhunalyn.batumbakal@gmail.com", "Dormasa@123");
            Assert.That(loginAfterRestore, Is.Not.Null);

            Accommodation resumedListing = await _db.Accommodations.FirstAsync(a => a.Id == _listingId);
            Assert.That(resumedListing.ListingStatus, Is.EqualTo("Active"));
            Assert.That(resumedListing.IsActive, Is.True);

            var (restoreStudentOk, _) = await _adminService.RestoreUserAsync(_suspendedStudentId);
            Assert.That(restoreStudentOk, Is.True);
        }
    }
}
