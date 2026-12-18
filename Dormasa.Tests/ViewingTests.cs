using System.Globalization;
using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Dormasa.Tests
{
    [TestFixture]
    public class ViewingTests
    {
        private ApplicationDbContext _db = null!;
        private ViewingService _service = null!;
        private int _landlordId;
        private int _verifiedStudentId;
        private int _unverifiedStudentId;
        private int _listingId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaViewingTests_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);
            _service = new ViewingService(_db);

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

            var verifiedStudent = new AppUser
            {
                FullName = "Fretty Mae Domingo",
                Email = "frettymae.domingo@gmail.com",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var unverifiedStudent = new AppUser
            {
                FullName = "Kyuzhel Manginday",
                Email = "kyuzhel.manginday@gmail.com",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = false,
                AccountStatus = "Active"
            };

            _db.Universities.Add(campus);
            _db.Users.AddRange(landlord, verifiedStudent, unverifiedStudent);
            await _db.SaveChangesAsync();

            _landlordId = landlord.Id;
            _verifiedStudentId = verifiedStudent.Id;
            _unverifiedStudentId = unverifiedStudent.Id;

            var listing = new Accommodation
            {
                UniversityId = campus.Id,
                LandlordId = landlord.Id,
                Title = "Studio Type Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 7500m,
                DistanceMeters = 250,
                Address = "1920 Road 5, Sta. Mesa",
                AvailableSlots = 2,
                TotalSlots = 4,
                ListingStatus = "Active",
                IsActive = true
            };

            _db.Accommodations.Add(listing);
            await _db.SaveChangesAsync();
            _listingId = listing.Id;
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        private static DateTime GetNextNonSundayDate(int minDaysAhead = 2)
        {
            DateTime candidate = DateTime.Now.Date.AddDays(minDaysAhead);
            if (candidate.DayOfWeek == DayOfWeek.Sunday)
            {
                candidate = candidate.AddDays(1);
            }
            return candidate;
        }

        [Test]
        public async Task SubmitViewingBookingAsync_EnforcesVerificationAndPreventsDoubleBookedSlot()
        {
            DateTime targetDate = GetNextNonSundayDate(2);
            string dateIso = targetDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var unverifiedAttempt = await _service.SubmitViewingBookingAsync(_unverifiedStudentId, new BookViewingInputModel
            {
                AccommodationId = _listingId,
                SelectedDateIso = dateIso,
                SelectedTimeSlot = "2:00 PM",
                VisitorCount = 1
            });

            Assert.That(unverifiedAttempt.Success, Is.False);

            var validBooking = await _service.SubmitViewingBookingAsync(_verifiedStudentId, new BookViewingInputModel
            {
                AccommodationId = _listingId,
                SelectedDateIso = dateIso,
                SelectedTimeSlot = "2:00 PM",
                VisitorCount = 2,
                StudentNote = "Is the guard there on weekends?"
            });

            Assert.That(validBooking.Success, Is.True);
            Assert.That(validBooking.Booking, Is.Not.Null);
            Assert.That(validBooking.Booking!.Status, Is.EqualTo("Pending"));

            var duplicateSlotAttempt = await _service.SubmitViewingBookingAsync(_verifiedStudentId, new BookViewingInputModel
            {
                AccommodationId = _listingId,
                SelectedDateIso = dateIso,
                SelectedTimeSlot = "2:00 PM",
                VisitorCount = 1
            });

            Assert.That(duplicateSlotAttempt.Success, Is.False);
            Assert.That(duplicateSlotAttempt.Message, Does.Contain("taken"));
        }

        [Test]
        public async Task ConfirmDeclineAndCancelBooking_UpdatesStatusesAndLandlordKpiCounts()
        {
            DateTime d1 = GetNextNonSundayDate(2);
            DateTime d2 = GetNextNonSundayDate(4);

            var first = await _service.SubmitViewingBookingAsync(_verifiedStudentId, new BookViewingInputModel
            {
                AccommodationId = _listingId,
                SelectedDateIso = d1.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                SelectedTimeSlot = "10:00 AM",
                VisitorCount = 1
            });

            var second = await _service.SubmitViewingBookingAsync(_verifiedStudentId, new BookViewingInputModel
            {
                AccommodationId = _listingId,
                SelectedDateIso = d2.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                SelectedTimeSlot = "3:00 PM",
                VisitorCount = 2
            });

            Assert.That(await _service.GetPendingCountForLandlordAsync(_landlordId), Is.EqualTo(2));

            var confirmRes = await _service.ConfirmBookingAsync(_landlordId, first.Booking!.Id);
            var declineRes = await _service.DeclineBookingAsync(_landlordId, second.Booking!.Id);

            Assert.That(confirmRes.Success, Is.True);
            Assert.That(declineRes.Success, Is.True);

            LandlordBookingsViewModel landlordVm = await _service.GetLandlordBookingsAsync(_landlordId);
            Assert.That(landlordVm.WaitingCount, Is.EqualTo(0));
            Assert.That(landlordVm.ConfirmedItems.Count, Is.EqualTo(1));
            Assert.That(landlordVm.DeclinedCount, Is.EqualTo(1));

            var cancelRes = await _service.CancelBookingAsync(_verifiedStudentId, first.Booking.Id, isLandlord: false);
            Assert.That(cancelRes.Success, Is.True);

            StudentViewingsViewModel studentVm = await _service.GetStudentViewingsAsync(_verifiedStudentId);
            Assert.That(studentVm.UpcomingCount, Is.EqualTo(0));
            Assert.That(studentVm.CancelledCount, Is.EqualTo(2));
        }

        [Test]
        public async Task ViewingHoursAndBlockedDates_BlocksSelectedDateAndUpdatesCustomSchedule()
        {
            DateTime blockedDate = GetNextNonSundayDate(5);
            string blockedIso = blockedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            var updateHours = await _service.UpdateViewingHoursAsync(
                _landlordId,
                startHour: 8,
                endHour: 16,
                isSundayOpen: true,
                visitLengthMinutes: 45,
                slotsPerHour: 2);

            Assert.That(updateHours.Success, Is.True);

            var addBlock = await _service.AddBlockedDateAsync(_landlordId, blockedIso);
            Assert.That(addBlock.Success, Is.True);

            var blockedAttempt = await _service.SubmitViewingBookingAsync(_verifiedStudentId, new BookViewingInputModel
            {
                AccommodationId = _listingId,
                SelectedDateIso = blockedIso,
                SelectedTimeSlot = "9:00 AM",
                VisitorCount = 1
            });

            Assert.That(blockedAttempt.Success, Is.False);
            Assert.That(blockedAttempt.Message, Does.Contain("blocked"));

            LandlordBookingsViewModel vm = await _service.GetLandlordBookingsAsync(_landlordId);
            Assert.That(vm.ViewingHours.WeekdayHoursLabel, Is.EqualTo("8:00 AM – 4:00 PM"));
            Assert.That(vm.ViewingHours.SundayHoursLabel, Is.EqualTo("8:00 AM – 4:00 PM"));
            Assert.That(vm.ViewingHours.SlotsPerHourLabel, Is.EqualTo("2 viewings"));
        }
    }
}