using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class PostListingTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static IFormFile CreatePhotoFile(string name, int bytes = 256)
        {
            var stream = new MemoryStream(new byte[bytes]);
            return new FormFile(stream, 0, bytes, "UploadedPhotos", name);
        }

        private static async Task<(AppUser Landlord, University Campus)> SeedBaseAsync(ApplicationDbContext db)
        {
            var ana = new AppUser
            {
                FullName = "Ana R.",
                Email = "ana.r@dormasa.ph",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            db.Users.Add(ana);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            return (ana, pup);
        }

        [Test]
        public async Task SaveListingAsync_PublishWithFewerThan3Photos_ReturnsPhotoValidationError()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var model = new PostListingViewModel
            {
                Title = "Sampaguita Dorm",
                AccommodationType = "Dorm",
                DormType = "Female-only",
                RoomType = "Shared",
                BedsPerRoom = 4,
                UniversityId = pup.Id,
                DistanceMeters = 250,
                Address = "12 Teresa St., Sta. Mesa, Manila",
                MonthlyRent = 4500m,
                TotalSlots = 12,
                AvailableSlots = 3,
                UploadedPhotos = new List<IFormFile> { CreatePhotoFile("p1.jpg"), CreatePhotoFile("p2.jpg") },
                Amenities = new List<string> { "Free Wi-Fi" },
                Description = "A female-only dormitory near PUP campus.",
                SubmitAction = "publish"
            };

            // Act
            var result = await service.SaveListingAsync(ana.Id, model, tempRoot);

            // Assert
            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Does.Contain("At least 3 photos"));
        }

        [Test]
        public async Task SaveListingAsync_SaveAsDraftWithIncompleteFields_CreatesInactiveDraft()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var draftModel = new PostListingViewModel
            {
                Title = "Narra Studio",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                BedsPerRoom = 1,
                UniversityId = pup.Id,
                MonthlyRent = 8000m,
                SubmitAction = "draft"
            };

            // Act
            var result = await service.SaveListingAsync(ana.Id, draftModel, tempRoot);

            // Assert
            Assert.That(result.Success, Is.True);
            Assert.That(result.Listing, Is.Not.Null);
            Assert.That(result.Listing!.ListingStatus, Is.EqualTo("Draft"));
            Assert.That(result.Listing.IsActive, Is.False);
        }

        [Test]
        public async Task SaveListingAsync_PublishCompleteListingWith3Photos_CreatesActiveListingWithCover()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var model = new PostListingViewModel
            {
                Title = "Teresa Heights Dorm",
                AccommodationType = "Dorm",
                DormType = "Female-only",
                RoomType = "Shared",
                BedsPerRoom = 4,
                UniversityId = pup.Id,
                DistanceMeters = 220,
                Address = "88 Teresa St., Sta. Mesa, Manila",
                MonthlyRent = 4500m,
                TotalSlots = 12,
                AvailableSlots = 3,
                UploadedPhotos = new List<IFormFile>
                {
                    CreatePhotoFile("cover.jpg"),
                    CreatePhotoFile("room.png"),
                    CreatePhotoFile("study.jpg")
                },
                Amenities = new List<string> { "Free Wi-Fi", "Study area" },
                Description = "Clean rooms, study lounge, and 24-hour guard duty near PUP.",
                SubmitAction = "publish"
            };

            try
            {
                // Act
                var result = await service.SaveListingAsync(ana.Id, model, tempRoot);

                // Assert
                Assert.That(result.Success, Is.True);
                Assert.That(result.Listing, Is.Not.Null);
                Assert.That(result.Listing!.ListingStatus, Is.EqualTo("Active"));
                Assert.That(result.Listing.IsActive, Is.True);
                Assert.That(result.Listing.ImageUrl, Is.Not.Null);
                Assert.That(result.Listing.RoomCapacityLabel, Is.EqualTo("Shared, 4 per room"));
            }
            finally
            {
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
        }

        [Test]
        public async Task SaveListingAsync_EditExistingDraft_UpdatesAndPublishesListing()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (ana, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var draftResult = await service.SaveListingAsync(ana.Id, new PostListingViewModel
            {
                Title = "Narra Studio",
                UniversityId = pup.Id,
                MonthlyRent = 8000m,
                SubmitAction = "draft"
            }, tempRoot);

            var editModel = new PostListingViewModel
            {
                Id = draftResult.Listing!.Id,
                Title = "Narra Studio Updated",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                BedsPerRoom = 1,
                UniversityId = pup.Id,
                DistanceMeters = 500,
                Address = "45 Pureza St., Sta. Mesa, Manila",
                MonthlyRent = 8000m,
                TotalSlots = 4,
                AvailableSlots = 2,
                ExistingPlaceholderPhotos = 3,
                Amenities = new List<string> { "Free Wi-Fi", "Air conditioning" },
                Description = "Renovated private studio units near PUP and LRT-2 Pureza.",
                SubmitAction = "publish"
            };

            // Act
            var updateResult = await service.SaveListingAsync(ana.Id, editModel, tempRoot);

            // Assert
            Assert.That(updateResult.Success, Is.True);
            Assert.That(await db.Accommodations.CountAsync(), Is.EqualTo(1));
            Assert.That(updateResult.Listing!.Title, Is.EqualTo("Narra Studio Updated"));
            Assert.That(updateResult.Listing.ListingStatus, Is.EqualTo("Active"));
        }
    }
}