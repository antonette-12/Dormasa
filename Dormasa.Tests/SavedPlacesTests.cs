using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Dormasa.Tests
{
    public class SavedPlacesTests
    {
        private ApplicationDbContext _db = null!;
        private AccommodationService _service = null!;
        private int _studentId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: $"SavedPlacesDb_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);
            _service = new AccommodationService(_db);

            var campus = new University
            {
                Name = "Polytechnic University of the Philippines - Sta. Mesa",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            var landlord = new AppUser
            {
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                PasswordHash = "hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var student = new AppUser
            {
                FullName = "Antonette Reyes",
                Email = "reyesantonette556@gmail.com",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            _db.Universities.Add(campus);
            _db.Users.AddRange(landlord, student);
            await _db.SaveChangesAsync();
            _studentId = student.Id;

            var firstPlace = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Silk Residences Shared Dorm",
                AccommodationType = "Condo unit",
                DormType = "Co-ed",
                RoomType = "Shared",
                MonthlyRent = 4250m,
                DistanceMeters = 663,
                Address = "Santol Ext., Sta. Mesa",
                AverageRating = 4.8m,
                ReviewCount = 12,
                AvailableSlots = 3,
                TotalSlots = 8,
                ListingStatus = "Active",
                IsActive = true
            };

            var secondPlace = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Studio Type Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 7500m,
                DistanceMeters = 691,
                Address = "1920 Road 5, Sta. Mesa",
                AverageRating = 4.7m,
                ReviewCount = 10,
                AvailableSlots = 2,
                TotalSlots = 6,
                ListingStatus = "Active",
                IsActive = true
            };

            var fullPlace = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Solo Dorm Room",
                AccommodationType = "Bedspace",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 2967m,
                DistanceMeters = 299,
                Address = "Teresa St., Sta. Mesa",
                AverageRating = 3.9m,
                ReviewCount = 5,
                AvailableSlots = 0,
                TotalSlots = 4,
                ListingStatus = "Full",
                IsActive = false
            };

            var draftPlace = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Unpublished Draft",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 5000m,
                DistanceMeters = 500,
                Address = "Pureza St.",
                AvailableSlots = 4,
                TotalSlots = 4,
                ListingStatus = "Draft",
                IsActive = false
            };

            _db.Accommodations.AddRange(firstPlace, secondPlace, fullPlace, draftPlace);
            await _db.SaveChangesAsync();

            _db.SavedListings.AddRange(
                new SavedListing
                {
                    UserId = _studentId,
                    AccommodationId = firstPlace.Id,
                    SavedAt = new DateTime(2026, 12, 6, 8, 0, 0, DateTimeKind.Utc)
                },
                new SavedListing
                {
                    UserId = _studentId,
                    AccommodationId = secondPlace.Id,
                    SavedAt = new DateTime(2026, 12, 5, 8, 0, 0, DateTimeKind.Utc)
                },
                new SavedListing
                {
                    UserId = _studentId,
                    AccommodationId = fullPlace.Id,
                    SavedAt = new DateTime(2026, 11, 20, 8, 0, 0, DateTimeKind.Utc)
                },
                new SavedListing
                {
                    UserId = _studentId,
                    AccommodationId = draftPlace.Id,
                    SavedAt = new DateTime(2026, 12, 7, 8, 0, 0, DateTimeKind.Utc)
                });

            await _db.SaveChangesAsync();
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task GetSavedPlacesAsync_AllFilter_ExcludesDraftsAndComputesTabCounts()
        {
            SavedPlacesViewModel result = await _service.GetSavedPlacesAsync(_studentId, "All", "Recent");

            Assert.That(result.TotalSavedCount, Is.EqualTo(3));
            Assert.That(result.AvailableCount, Is.EqualTo(2));
            Assert.That(result.FullCount, Is.EqualTo(1));
            Assert.That(result.Items.Count, Is.EqualTo(3));
            Assert.That(result.Items[0].Listing.Title, Is.EqualTo("Silk Residences Shared Dorm"));
        }

        [Test]
        public async Task GetSavedPlacesAsync_AvailableAndFullFilters_FilterItemsWhilePreservingPillCounts()
        {
            SavedPlacesViewModel availableOnly = await _service.GetSavedPlacesAsync(_studentId, "Available", "Recent");
            SavedPlacesViewModel fullOnly = await _service.GetSavedPlacesAsync(_studentId, "Full", "Recent");

            Assert.That(availableOnly.Items.Count, Is.EqualTo(2));
            Assert.That(availableOnly.Items.All(i => i.IsAvailable), Is.True);
            Assert.That(availableOnly.TotalSavedCount, Is.EqualTo(3));

            Assert.That(fullOnly.Items.Count, Is.EqualTo(1));
            Assert.That(fullOnly.Items[0].IsAvailable, Is.False);
            Assert.That(fullOnly.Items[0].Listing.Title, Is.EqualTo("Solo Dorm Room"));
        }

        [Test]
        public async Task GetSavedPlacesAsync_SortByPriceAsc_OrdersLowestRentFirst()
        {
            SavedPlacesViewModel sorted = await _service.GetSavedPlacesAsync(_studentId, "All", "PriceAsc");

            Assert.That(sorted.Items[0].Listing.MonthlyRent, Is.EqualTo(2967m));
            Assert.That(sorted.Items[1].Listing.MonthlyRent, Is.EqualTo(4250m));
            Assert.That(sorted.Items[2].Listing.MonthlyRent, Is.EqualTo(7500m));
        }
    }
}
