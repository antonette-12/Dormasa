using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class SettingsTests
    {
        private ApplicationDbContext _db = null!;
        private AuthService _authService = null!;
        private SettingsService _settingsService = null!;
        private int _studentId;
        private int _pupId;
        private string _tempWebRoot = null!;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaSettingsTest_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);
            _authService = new AuthService(_db);
            _settingsService = new SettingsService(_db, _authService);
            _tempWebRoot = Path.Combine(Path.GetTempPath(), $"DormasaSettingsWebRoot_{Guid.NewGuid():N}");

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines - Sta. Mesa",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            _db.Universities.Add(pup);
            await _db.SaveChangesAsync();
            _pupId = pup.Id;

            var student = new AppUser
            {
                FullName = "Haytham Ezio",
                Email = "haytham.ezio@gmail.com",
                MobileNumber = "0920 940 6604",
                PasswordHash = _authService.HashPassword("Dormasa@123"),
                Role = "Student",
                IsIdVerified = true,
                NotifyNewMessages = true,
                NotifyRentalUpdates = true,
                NotifyTips = false
            };

            _db.Users.Add(student);
            await _db.SaveChangesAsync();
            _studentId = student.Id;
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
            if (Directory.Exists(_tempWebRoot))
            {
                Directory.Delete(_tempWebRoot, recursive: true);
            }
        }

        [Test]
        public async Task GetSettingsAsync_VerifiedStudent_ReturnsDefaultUniversityAndVerificationMetadata()
        {
            SettingsViewModel? vm = await _settingsService.GetSettingsAsync(_studentId);

            Assert.That(vm, Is.Not.Null);
            Assert.That(vm!.Initials, Is.EqualTo("HE"));
            Assert.That(vm.PreferredUniversityId, Is.EqualTo(_pupId));
            Assert.That(vm.IsIdVerified, Is.True);
            Assert.That(vm.VerifiedIdType, Is.EqualTo("Valid ID"));
        }

        [Test]
        public async Task UpdateProfileAsync_ChangingLegalName_UpdatesProfileAndRequiresReverification()
        {
            var input = new UpdateProfileInputModel
            {
                FullName = "Haytham Kenway Ezio",
                Email = "haytham.ezio@gmail.com",
                MobileNumber = "0917 999 8888",
                PreferredUniversityId = _pupId
            };

            var (success, message, updatedUser) = await _settingsService.UpdateProfileAsync(_studentId, input, _tempWebRoot);

            Assert.That(success, Is.True);
            Assert.That(message, Does.Contain("verify your ID again"));
            Assert.That(updatedUser, Is.Not.Null);
            Assert.That(updatedUser!.IsIdVerified, Is.False);
            Assert.That(updatedUser.MobileNumber, Is.EqualTo("0917 999 8888"));
        }

        [Test]
        public async Task UpdatePasswordAsync_ValidCurrentAndStrongNewPassword_UpdatesPasswordHash()
        {
            var input = new ChangePasswordInputModel
            {
                CurrentPassword = "Dormasa@123",
                NewPassword = "NewPassword99",
                ConfirmNewPassword = "NewPassword99"
            };

            var (success, _) = await _settingsService.UpdatePasswordAsync(_studentId, input);

            Assert.That(success, Is.True);

            AppUser reloaded = await _db.Users.FirstAsync(u => u.Id == _studentId);
            Assert.That(_authService.VerifyPassword("NewPassword99", reloaded.PasswordHash), Is.True);
        }

        [Test]
        public async Task UpdatePasswordAsync_WeakPasswordWithoutNumber_ReturnsFailure()
        {
            var input = new ChangePasswordInputModel
            {
                CurrentPassword = "Dormasa@123",
                NewPassword = "LettersOnlyPassword",
                ConfirmNewPassword = "LettersOnlyPassword"
            };

            var (success, message) = await _settingsService.UpdatePasswordAsync(_studentId, input);

            Assert.That(success, Is.False);
            Assert.That(message, Does.Contain("letter and a number"));
        }

        [Test]
        public async Task UpdateNotificationsAsync_TogglesPreferences_PersistsToDatabase()
        {
            bool ok = await _settingsService.UpdateNotificationsAsync(
                _studentId,
                notifyNewMessages: false,
                notifyRentalUpdates: true,
                notifyTips: true);

            Assert.That(ok, Is.True);

            AppUser reloaded = await _db.Users.FirstAsync(u => u.Id == _studentId);
            Assert.That(reloaded.NotifyNewMessages, Is.False);
            Assert.That(reloaded.NotifyRentalUpdates, Is.True);
            Assert.That(reloaded.NotifyTips, Is.True);
        }

        [Test]
        public async Task DeleteAccountAsync_ExistingUser_RemovesUserAndLinkedRecords()
        {
            var (success, _) = await _settingsService.DeleteAccountAsync(_studentId);

            Assert.That(success, Is.True);
            Assert.That(await _db.Users.AnyAsync(u => u.Id == _studentId), Is.False);
        }

        [Test]
        public async Task UpdatePasswordAsync_WithEmailVerificationService_RequiresValid6DigitCode()
        {
            var emailVerification = new EmailVerificationService(_db);
            var gatedSettingsService = new SettingsService(_db, _authService, emailVerification);

            var sendRes = await emailVerification.SendVerificationCodeAsync("haytham.ezio@gmail.com", "ChangePassword");
            Assert.That(sendRes.Success, Is.True);

            EmailVerificationCode savedCode = await _db.EmailVerificationCodes.FirstAsync();

            var wrongCodeAttempt = await gatedSettingsService.UpdatePasswordAsync(_studentId, new ChangePasswordInputModel
            {
                CurrentPassword = "Dormasa@123",
                NewPassword = "UpdatedPass88",
                ConfirmNewPassword = "UpdatedPass88",
                VerificationCode = "000000"
            });

            Assert.That(wrongCodeAttempt.Success, Is.False);

            var validCodeAttempt = await gatedSettingsService.UpdatePasswordAsync(_studentId, new ChangePasswordInputModel
            {
                CurrentPassword = "Dormasa@123",
                NewPassword = "UpdatedPass88",
                ConfirmNewPassword = "UpdatedPass88",
                VerificationCode = savedCode.Code
            });

            Assert.That(validCodeAttempt.Success, Is.True);

            AppUser reloaded = await _db.Users.FirstAsync(u => u.Id == _studentId);
            Assert.That(_authService.VerifyPassword("UpdatedPass88", reloaded.PasswordHash), Is.True);
        }
    }
}