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
            using var controller = new AccountController(authService);
            var model = new LoginViewModel
            {
                Email = "unknown.user@gmail.com",
                Password = "WrongPassword123"
            };

            IActionResult actionResult = await controller.Login(model);

            Assert.That(actionResult, Is.InstanceOf<ViewResult>());
            Assert.That(controller.ModelState.IsValid, Is.False);
        }

        [Test]
        public async Task LoginPost_ValidLandlord_RedirectsToLandlordDashboard()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);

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

            using var controller = new AccountController(authService);
            var model = new LoginViewModel
            {
                Email = "mariachristinareyes8@gmail.com",
                Password = "Dormasa@123",
                RememberMe = true
            };

            IActionResult actionResult = await controller.Login(model);

            Assert.That(actionResult, Is.InstanceOf<RedirectToActionResult>());
            var redirect = (RedirectToActionResult)actionResult;
            Assert.That(redirect.ControllerName, Is.EqualTo("Landlord"));
            Assert.That(redirect.ActionName, Is.EqualTo("Dashboard"));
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
                AcceptTerms = true
            };

            var (success, errorMessage, user) = await authService.RegisterAsync(duplicateModel);

            Assert.That(success, Is.False);
            Assert.That(user, Is.Null);
            Assert.That(errorMessage, Does.Contain("already exists"));
        }

        [Test]
        public async Task RegisterPost_ValidLandlord_RedirectsToVerifyIdentity()
        {
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);

            using var controller = new AccountController(authService);
            var model = new RegisterViewModel
            {
                Role = "Landlord",
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                MobileNumber = "0921 850 5505",
                Password = "Dormasa@123",
                AcceptTerms = true
            };

            IActionResult result = await controller.Register(model);

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(await db.Users.CountAsync(), Is.EqualTo(1));
        }
    }
}
