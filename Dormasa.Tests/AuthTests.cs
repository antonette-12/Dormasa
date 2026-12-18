using Dormasa.Web.Controllers;
using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class AuthTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Test]
        public void HashPassword_EmptyInput_ThrowsArgumentException()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);

            Assert.That(() => authService.HashPassword("   "), Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void VerifyPassword_ValidAndInvalidPasswords_ReturnsExpectedResult()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            string hash = authService.HashPassword("Dormasa@123");

            bool validMatch = authService.VerifyPassword("Dormasa@123", hash);
            bool wrongMatch = authService.VerifyPassword("WrongPass!", hash);

            Assert.That(validMatch, Is.True);
            Assert.That(wrongMatch, Is.False);
        }

        [Test]
        public async Task AuthenticateAsync_ActiveUserWithCorrectPassword_ReturnsUser()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            db.Users.Add(new AppUser
            {
                FullName = "Antonette Reyes",
                Email = "reyesantonette556@gmail.com",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            });
            await db.SaveChangesAsync();

            AppUser? result = await authService.AuthenticateAsync("  REYESANTONETTE556@gmail.com ", "Dormasa@123");

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Email, Is.EqualTo("reyesantonette556@gmail.com"));
        }

        [Test]
        public async Task AuthenticateAsync_SuspendedAccount_ReturnsNull()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            db.Users.Add(new AppUser
            {
                FullName = "Keanu Reeves",
                Email = "keanu.reeves@gmail.com",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Student",
                AccountStatus = "Suspended"
            });
            await db.SaveChangesAsync();

            AppUser? result = await authService.AuthenticateAsync("keanu.reeves@gmail.com", "Dormasa@123");

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task LoginPost_InvalidCredentials_ReturnsViewWithError()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            var emailService = new EmailVerificationService(db);
            using var controller = new AccountController(authService, emailService);
            var model = new LoginViewModel
            {
                Email = "unknown.user@gmail.com",
                Password = "WrongPassword123",
                VerificationCode = "123456"
            };

            IActionResult actionResult = await controller.Login(model);

            Assert.That(actionResult, Is.InstanceOf<ViewResult>());
            Assert.That(controller.ModelState.IsValid, Is.False);
        }

        [Test]
        public async Task LoginPost_ValidLandlordWithVerificationCode_RedirectsToLandlordDashboard()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            var emailService = new EmailVerificationService(db);

            db.Users.Add(new AppUser
            {
                FullName = "Maria Christina Reyes",
                Email = "mariachristinareyes8@gmail.com",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            });
            await db.SaveChangesAsync();

            var sendRes = await emailService.SendVerificationCodeAsync("mariachristinareyes8@gmail.com", "Login");
            Assert.That(sendRes.Success, Is.True);

            EmailVerificationCode savedCode = await db.EmailVerificationCodes.FirstAsync();

            using var controller = new AccountController(authService, emailService);
            var model = new LoginViewModel
            {
                Email = "mariachristinareyes8@gmail.com",
                Password = "Dormasa@123",
                VerificationCode = savedCode.Code,
                RememberMe = true
            };

            IActionResult actionResult = await controller.Login(model);

            Assert.That(actionResult, Is.InstanceOf<RedirectToActionResult>());
            var redirect = (RedirectToActionResult)actionResult;
            Assert.That(redirect.ControllerName, Is.EqualTo("Landlord"));
            Assert.That(redirect.ActionName, Is.EqualTo("Dashboard"));
        }

        [Test]
        public async Task LoginPost_WrongVerificationCode_BlocksLoginAndAddsModelError()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            var emailService = new EmailVerificationService(db);

            db.Users.Add(new AppUser
            {
                FullName = "Antonette Reyes",
                Email = "reyesantonette556@gmail.com",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            });
            await db.SaveChangesAsync();

            await emailService.SendVerificationCodeAsync("reyesantonette556@gmail.com", "Login");

            using var controller = new AccountController(authService, emailService);
            var model = new LoginViewModel
            {
                Email = "reyesantonette556@gmail.com",
                Password = "Dormasa@123",
                VerificationCode = "000000"
            };

            IActionResult result = await controller.Login(model);

            Assert.That(result, Is.InstanceOf<ViewResult>());
            Assert.That(controller.ModelState.IsValid, Is.False);
        }

        [Test]
        public async Task RegisterAsync_NewValidStudent_CreatesHashedUnverifiedUser()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            var model = new RegisterViewModel
            {
                Role = "Student",
                FullName = "Fretty Mae Domingo",
                Email = "frettymae.domingo@gmail.com",
                MobileNumber = "0921 950 6605",
                Password = "Dormasa@123",
                VerificationCode = "123456",
                AcceptTerms = true
            };

            var (success, errorMessage, user) = await authService.RegisterAsync(model);

            Assert.That(success, Is.True);
            Assert.That(errorMessage, Is.Null);
            Assert.That(user, Is.Not.Null);
            Assert.That(user!.Role, Is.EqualTo("Student"));
            Assert.That(user.IsIdVerified, Is.False);
            Assert.That(authService.VerifyPassword("Dormasa@123", user.PasswordHash), Is.True);
        }

        [Test]
        public async Task RegisterAsync_DuplicateEmail_ReturnsFailureError()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            db.Users.Add(new AppUser
            {
                FullName = "Haytham Ezio",
                Email = "haytham.ezio@gmail.com",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Student",
                AccountStatus = "Active"
            });
            await db.SaveChangesAsync();

            var duplicateModel = new RegisterViewModel
            {
                Role = "Student",
                FullName = "Haytham Ezio",
                Email = "  HAYTHAM.EZIO@gmail.com ",
                MobileNumber = "0920 940 6604",
                Password = "Dormasa@123",
                VerificationCode = "123456",
                AcceptTerms = true
            };

            var (success, errorMessage, user) = await authService.RegisterAsync(duplicateModel);

            Assert.That(success, Is.False);
            Assert.That(user, Is.Null);
            Assert.That(errorMessage, Does.Contain("already exists"));
        }

        [Test]
        public async Task RegisterPost_ValidLandlordWithVerificationCode_RedirectsToVerifyIdentity()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            var emailService = new EmailVerificationService(db);

            var sendRes = await emailService.SendVerificationCodeAsync("jhunalyn.batumbakal@gmail.com", "Register");
            Assert.That(sendRes.Success, Is.True);

            EmailVerificationCode savedCode = await db.EmailVerificationCodes.FirstAsync();

            using var controller = new AccountController(authService, emailService);
            var model = new RegisterViewModel
            {
                Role = "Landlord",
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                MobileNumber = "0921 850 5505",
                Password = "Dormasa@123",
                VerificationCode = savedCode.Code,
                AcceptTerms = true
            };

            IActionResult result = await controller.Register(model);

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(await db.Users.CountAsync(), Is.EqualTo(1));
        }

        [Test]
        public async Task EmailVerificationService_EnforcesCooldownAnd10MinuteExpiration()
        {
            using var db = CreateInMemoryContext();
            var emailService = new EmailVerificationService(db);

            var firstSend = await emailService.SendVerificationCodeAsync("malou.wang@gmail.com", "Register");
            Assert.That(firstSend.Success, Is.True);
            Assert.That(firstSend.CooldownSeconds, Is.EqualTo(60));

            var immediateResend = await emailService.SendVerificationCodeAsync("malou.wang@gmail.com", "Register");
            Assert.That(immediateResend.Success, Is.False);
            Assert.That(immediateResend.CooldownSeconds, Is.GreaterThan(0));

            EmailVerificationCode record = await db.EmailVerificationCodes.FirstAsync();
            record.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();

            var expiredVerify = await emailService.VerifyCodeAsync("malou.wang@gmail.com", record.Code, "Register");
            Assert.That(expiredVerify.Success, Is.False);
            Assert.That(expiredVerify.ErrorMessage, Does.Contain("expired"));
        }
    }
}
