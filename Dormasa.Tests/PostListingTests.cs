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
            var landlord = new AppUser
            {
                FullName = "Lucio Margallo",
                Email = "lucio.margallo@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila",
                Latitude = 14.5979,
                Longitude = 121.0108
            };

            db.Users.Add(landlord);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            return (landlord, pup);
        }

        [Test]
        public async Task GetPostListingModelAsync_NewListing_StartsEmptyWithZeroPlaceholderPhotos()
        {
            using var db = CreateInMemoryContext();
            var (landlord, _) = await SeedBaseAsync(db);
            var service = new LandlordService(db);

            PostListingViewModel? model = await service.GetPostListingModelAsync(landlord.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model!.ExistingPlaceholderPhotos, Is.EqualTo(0));
            Assert.That(model.MonthlyRent, Is.Null);
            Assert.That(model.TotalSlots, Is.Null);
            Assert.That(model.AvailableSlots, Is.Null);
            Assert.That(model.Amenities, Is.Empty);
        }

        [Test]
        public async Task SaveListingAsync_PublishWithFewerThan3Photos_ReturnsPhotoValidationError()
        {
            using var db = CreateInMemoryContext();
            var (landlord, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var model = new PostListingViewModel
            {
                Title = "Teresa Student Bedspace",
                AccommodationType = "Bedspace",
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
                Description = "A female-only bedspace near PUP campus.",
                SubmitAction = "publish"
            };

            var result = await service.SaveListingAsync(landlord.Id, model, tempRoot);

            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Does.Contain("At least 3 photos"));
        }

        [Test]
        public async Task SaveListingAsync_MoreThan10Photos_ReturnsMaxPhotoLimitError()
        {
            using var db = CreateInMemoryContext();
            var (landlord, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var elevenPhotos = Enumerable.Range(1, 11)
                .Select(i => CreatePhotoFile($"p{i}.jpg"))
                .ToList();

            var model = new PostListingViewModel
            {
                Title = "Pureza Suites",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                UniversityId = pup.Id,
                Address = "10 Pureza St., Sta. Mesa, Manila",
                MonthlyRent = 7500m,
                TotalSlots = 6,
                AvailableSlots = 2,
                UploadedPhotos = elevenPhotos,
                Amenities = new List<string> { "Free Wi-Fi" },
                Description = "Spacious units near PUP.",
                SubmitAction = "publish"
            };

            var result = await service.SaveListingAsync(landlord.Id, model, tempRoot);

            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Does.Contain("up to 10 photos"));
        }

        [Test]
        public async Task SaveListingAsync_PublishCondoUnitAndPrivateRoom_LocksBedsToOneAndCalculatesMapRadiusDistance()
        {
            using var db = CreateInMemoryContext();
            var (landlord, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var model = new PostListingViewModel
            {
                Title = "Silk Residences Condo",
                AccommodationType = "Condo unit",
                DormType = "Co-ed",
                RoomType = "Private",
                BedsPerRoom = null,
                UniversityId = pup.Id,
                Latitude = 14.6024,
                Longitude = 121.0108,
                Address = "Santol Ext., Sta. Mesa, Manila",
                MonthlyRent = 9500m,
                TotalSlots = 4,
                AvailableSlots = 2,
                UploadedPhotos = new List<IFormFile>
                {
                    CreatePhotoFile("cover.jpg"),
                    CreatePhotoFile("room.png"),
                    CreatePhotoFile("lobby.jpg")
                },
                Amenities = new List<string> { "Free Wi-Fi", "Air conditioning" },
                Description = "Private condo unit within walking distance of PUP.",
                SubmitAction = "publish"
            };

            try
            {
                var result = await service.SaveListingAsync(landlord.Id, model, tempRoot);

                Assert.That(result.Success, Is.True);
                Assert.That(result.Listing, Is.Not.Null);
                Assert.That(result.Listing!.AccommodationType, Is.EqualTo("Condo unit"));
                Assert.That(result.Listing.BedsPerRoom, Is.EqualTo(1));
                Assert.That(result.Listing.RoomCapacityLabel, Is.EqualTo("Private room"));
                Assert.That(result.Listing.DistanceMeters, Is.InRange(480, 520));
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
            using var db = CreateInMemoryContext();
            var (landlord, pup) = await SeedBaseAsync(db);
            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var draftResult = await service.SaveListingAsync(landlord.Id, new PostListingViewModel
            {
                Title = "Pureza Studio",
                UniversityId = pup.Id,
                MonthlyRent = 8000m,
                SubmitAction = "draft"
            }, tempRoot);

            var editModel = new PostListingViewModel
            {
                Id = draftResult.Listing!.Id,
                Title = "Pureza Studio Updated",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Shared",
                BedsPerRoom = 4,
                UniversityId = pup.Id,
                DistanceMeters = 500,
                Address = "45 Pureza St., Sta. Mesa, Manila",
                MonthlyRent = 8000m,
                TotalSlots = 4,
                AvailableSlots = 2,
                ExistingPlaceholderPhotos = 3,
                Amenities = new List<string> { "Free Wi-Fi", "Air conditioning" },
                Description = "Renovated shared apartment units near PUP and LRT-2 Pureza.",
                SubmitAction = "publish"
            };

            var updateResult = await service.SaveListingAsync(landlord.Id, editModel, tempRoot);

            Assert.That(updateResult.Success, Is.True);
            Assert.That(await db.Accommodations.CountAsync(), Is.EqualTo(1));
            Assert.That(updateResult.Listing!.Title, Is.EqualTo("Pureza Studio Updated"));
            Assert.That(updateResult.Listing.RoomCapacityLabel, Is.EqualTo("Shared, 4 per room"));
            Assert.That(updateResult.Listing.ListingStatus, Is.EqualTo("Active"));
        }

        [Test]
        public async Task SaveListingAsync_UnverifiedLandlord_BlocksPostingListing()
        {
            using var db = CreateInMemoryContext();
            var (_, pup) = await SeedBaseAsync(db);

            var unverifiedLandlord = new AppUser
            {
                FullName = "Nashty Ann",
                Email = "nashty.ann@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = false,
                AccountStatus = "Active"
            };
            db.Users.Add(unverifiedLandlord);
            await db.SaveChangesAsync();

            var service = new LandlordService(db);
            string tempRoot = Path.Combine(Path.GetTempPath(), "DormasaListingTests_" + Guid.NewGuid().ToString("N"));

            var result = await service.SaveListingAsync(unverifiedLandlord.Id, new PostListingViewModel
            {
                Title = "Unverified Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                UniversityId = pup.Id,
                Address = "10 Teresa St., Sta. Mesa, Manila",
                MonthlyRent = 6000m,
                TotalSlots = 4,
                AvailableSlots = 2,
                UploadedPhotos = new List<IFormFile>
                {
                    CreatePhotoFile("a.jpg"),
                    CreatePhotoFile("b.jpg"),
                    CreatePhotoFile("c.jpg")
                },
                Amenities = new List<string> { "Free Wi-Fi" },
                Description = "Clean private apartment units.",
                SubmitAction = "publish"
            }, tempRoot);

            Assert.That(result.Success, Is.False);
            Assert.That(result.ErrorMessage, Does.Contain("verify your ID"));
            Assert.That(await db.Accommodations.CountAsync(), Is.EqualTo(0));
        }
    }
}