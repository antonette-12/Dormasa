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
                FullName = "Ana Reyes",
                Email = "ana.r@dormasa.ph",
                PasswordHash = "hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var student = new AppUser
            {
                FullName = "Juan Dela Cruz",
                Email = "student@school.edu",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            _db.Universities.Add(campus);
            _db.Users.AddRange(landlord, student);
            await _db.SaveChangesAsync();
            _studentId = student.Id;

            var sampaguita = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Sampaguita Dorm",
                AccommodationType = "Dorm",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 4500m,
                DistanceMeters = 250,
                Address = "Teresa St., Sta. Mesa",
                AverageRating = 4.8m,
                ReviewCount = 52,
                AvailableSlots = 3,
                TotalSlots = 12,
                ListingStatus = "Active",
                IsActive = true
            };

            var luna = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Luna Residences",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 6500m,
                DistanceMeters = 750,
                Address = "V. Mapa St., Sta. Mesa",
                AverageRating = 4.7m,
                ReviewCount = 24,
                AvailableSlots = 2,
                TotalSlots = 6,
                ListingStatus = "Active",
                IsActive = true
            };

            var fullPlace = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Rizal Annex",
                AccommodationType = "Bedspace",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 3200m,
                DistanceMeters = 1100,
                Address = "Old Sta. Mesa",
                AverageRating = 3.9m,
                ReviewCount = 11,
                AvailableSlots = 0,
                TotalSlots = 10,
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

            _db.Accommodations.AddRange(sampaguita, luna, fullPlace, draftPlace);
            await _db.SaveChangesAsync();

            _db.SavedListings.AddRange(
                new SavedListing
                {
                    UserId = _studentId,
                    AccommodationId = sampaguita.Id,
                    SavedAt = new DateTime(2026, 12, 6, 8, 0, 0, DateTimeKind.Utc)
                },
                new SavedListing
                {
                    UserId = _studentId,
                    AccommodationId = luna.Id,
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
            Assert.That(result.Items[0].Listing.Title, Is.EqualTo("Sampaguita Dorm"));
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
            Assert.That(fullOnly.Items[0].Listing.Title, Is.EqualTo("Rizal Annex"));
        }

        [Test]
        public async Task GetSavedPlacesAsync_SortByPriceAsc_OrdersLowestRentFirst()
        {
            SavedPlacesViewModel sorted = await _service.GetSavedPlacesAsync(_studentId, "All", "PriceAsc");

            Assert.That(sorted.Items[0].Listing.MonthlyRent, Is.EqualTo(3200m));
            Assert.That(sorted.Items[1].Listing.MonthlyRent, Is.EqualTo(4500m));
            Assert.That(sorted.Items[2].Listing.MonthlyRent, Is.EqualTo(6500m));
        }
    }
}