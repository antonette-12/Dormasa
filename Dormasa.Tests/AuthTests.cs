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
        public async Task LoginPost_ValidCredentials_RedirectsToHomeIndex()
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
            Assert.That(redirect.ControllerName, Is.EqualTo("Home"));
            Assert.That(redirect.ActionName, Is.EqualTo("Index"));
        }
    }
}