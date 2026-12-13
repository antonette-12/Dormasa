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
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);

            // Act & Assert
            Assert.That(() => authService.HashPassword("   "), Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void VerifyPassword_ValidAndInvalidPasswords_ReturnsExpectedResult()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            string hash = authService.HashPassword("Dormasa@123");

            // Act
            bool validMatch = authService.VerifyPassword("Dormasa@123", hash);
            bool wrongMatch = authService.VerifyPassword("WrongPass!", hash);

            // Assert
            Assert.That(validMatch, Is.True);
            Assert.That(wrongMatch, Is.False);
        }

        [Test]
        public async Task AuthenticateAsync_ActiveUserWithCorrectPassword_ReturnsUser()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            db.Users.Add(new AppUser
            {
                FullName = "Juan Dela Cruz",
                Email = "student@school.edu",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            });
            await db.SaveChangesAsync();

            // Act
            AppUser? result = await authService.AuthenticateAsync("  STUDENT@school.edu ", "Dormasa@123");

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Email, Is.EqualTo("student@school.edu"));
        }

        [Test]
        public async Task AuthenticateAsync_SuspendedAccount_ReturnsNull()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            db.Users.Add(new AppUser
            {
                FullName = "Suspended User",
                Email = "blocked@school.edu",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Student",
                AccountStatus = "Suspended"
            });
            await db.SaveChangesAsync();

            // Act
            AppUser? result = await authService.AuthenticateAsync("blocked@school.edu", "Dormasa@123");

            // Assert
            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task LoginPost_InvalidCredentials_ReturnsViewWithError()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            using var controller = new AccountController(authService);
            var model = new LoginViewModel
            {
                Email = "unknown@school.edu",
                Password = "WrongPassword123"
            };

            // Act
            IActionResult actionResult = await controller.Login(model);

            // Assert
            Assert.That(actionResult, Is.InstanceOf<ViewResult>());
            Assert.That(controller.ModelState.IsValid, Is.False);
        }

        [Test]
        public async Task LoginPost_ValidLandlordCredentials_RedirectsToLandlordDashboard()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            db.Users.Add(new AppUser
            {
                FullName = "Maria Santos",
                Email = "landlord@dormasa.ph",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            });
            await db.SaveChangesAsync();

            using var controller = new AccountController(authService);
            var model = new LoginViewModel
            {
                Email = "landlord@dormasa.ph",
                Password = "Dormasa@123",
                RememberMe = true
            };

            // Act
            IActionResult actionResult = await controller.Login(model);

            // Assert
            Assert.That(actionResult, Is.InstanceOf<RedirectToActionResult>());
            var redirect = (RedirectToActionResult)actionResult;
            Assert.That(redirect.ControllerName, Is.EqualTo("Landlord"));
            Assert.That(redirect.ActionName, Is.EqualTo("Dashboard"));
        }

        [Test]
        public async Task RegisterAsync_NewValidStudent_CreatesHashedUnverifiedUser()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            var model = new RegisterViewModel
            {
                Role = "Student",
                FullName = "Ana Reyes",
                Email = "ana.reyes@school.edu",
                MobileNumber = "0917 555 1234",
                Password = "Dormasa@123",
                AcceptTerms = true
            };

            // Act
            var (success, errorMessage, user) = await authService.RegisterAsync(model);

            // Assert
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
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            db.Users.Add(new AppUser
            {
                FullName = "Existing Student",
                Email = "student@school.edu",
                PasswordHash = authService.HashPassword("Dormasa@123"),
                Role = "Student",
                AccountStatus = "Active"
            });
            await db.SaveChangesAsync();

            var duplicateModel = new RegisterViewModel
            {
                Role = "Student",
                FullName = "Another Student",
                Email = "  STUDENT@school.edu ",
                MobileNumber = "0918 123 4567",
                Password = "Dormasa@123",
                AcceptTerms = true
            };

            // Act
            var (success, errorMessage, user) = await authService.RegisterAsync(duplicateModel);

            // Assert
            Assert.That(success, Is.False);
            Assert.That(user, Is.Null);
            Assert.That(errorMessage, Does.Contain("already exists"));
        }

        [Test]
        public async Task RegisterPost_ValidLandlord_RedirectsToVerifyIdentity()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var authService = new AuthService(db);
            using var controller = new AccountController(authService);
            var model = new RegisterViewModel
            {
                Role = "Landlord",
                FullName = "Carlo Mendoza",
                Email = "carlo.landlord@dormasa.ph",
                MobileNumber = "0917 888 9999",
                Password = "Dormasa@123",
                AcceptTerms = true
            };

            // Act
            IActionResult result = await controller.Register(model);

            // Assert
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(await db.Users.CountAsync(), Is.EqualTo(1));
        }
    }
}