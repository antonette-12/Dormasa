using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class VerificationTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static IFormFile CreateFormFile(string fileName, int byteCount = 256)
        {
            var stream = new MemoryStream(new byte[byteCount]);
            return new FormFile(stream, 0, byteCount, "file", fileName);
        }

        [Test]
        public void ValidateFile_OversizedFile_ReturnsMaxSizeError()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var service = new VerificationService(db);
            var oversizedFile = new FormFile(new MemoryStream(), 0, 6 * 1024 * 1024, "IdFront", "large-id.jpg");

            // Act
            string? error = service.ValidateFile(oversizedFile, "ID - front");

            // Assert
            Assert.That(error, Does.Contain("5 MB or smaller"));
        }

        [Test]
        public void ValidateFile_InvalidExtension_ReturnsExtensionError()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var service = new VerificationService(db);
            IFormFile badFile = CreateFormFile("script.exe");

            // Act
            string? error = service.ValidateFile(badFile, "ID - back");

            // Assert
            Assert.That(error, Does.Contain("JPG, PNG, or PDF"));
        }

        [Test]
        public async Task SubmitVerificationAsync_ValidUploads_CreatesPendingVerificationRecord()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var user = new AppUser
            {
                FullName = "Ana Reyes",
                Email = "ana@school.edu",
                PasswordHash = "salt.hash",
                Role = "Student",
                AccountStatus = "Active"
            };
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var service = new VerificationService(db);
            string tempStorage = Path.Combine(Path.GetTempPath(), "DormasaTests_" + Guid.NewGuid().ToString("N"));

            var model = new VerifyIdentityViewModel
            {
                IdType = "Driver's license",
                IdFront = CreateFormFile("id-front.jpg"),
                IdBack = CreateFormFile("id-back.png"),
                SelfieWithId = CreateFormFile("selfie.jpg")
            };

            try
            {
                // Act
                var (success, errorMessage, verification) = await service.SubmitVerificationAsync(user.Id, model, tempStorage);

                // Assert
                Assert.That(success, Is.True);
                Assert.That(errorMessage, Is.Null);
                Assert.That(verification, Is.Not.Null);
                Assert.That(verification!.Status, Is.EqualTo("Pending"));
                Assert.That(verification.UserId, Is.EqualTo(user.Id));
                Assert.That(await db.IdVerifications.CountAsync(), Is.EqualTo(1));
            }
            finally
            {
                if (Directory.Exists(tempStorage))
                {
                    Directory.Delete(tempStorage, recursive: true);
                }
            }
        }
    }
}