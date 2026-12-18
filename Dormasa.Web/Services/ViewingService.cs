using System.Globalization;
using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Web.Services
{
    public class ViewingService : IViewingService
    {
        private readonly ApplicationDbContext _db;

        public ViewingService(ApplicationDbContext db)
        {
            _db = db;
        }

        public static List<string> BuildTimeSlots(int startHour, int endHour)
        {
            int safeStart = Math.Clamp(startHour, 6, 20);
            int safeEnd = Math.Clamp(endHour, safeStart + 1, 21);
            bool skipLunchHour = safeStart <= 11 && safeEnd >= 14;

            var slots = new List<string>();
            for (int h = safeStart; h < safeEnd; h++)
            {
                if (skipLunchHour && h == 12)
                {
                    continue;
                }

                slots.Add(FormatHourLabel(h));
            }

            if (slots.Count == 0)
            {
                slots.Add(FormatHourLabel(safeStart));
            }

            return slots;
        }

        public static string FormatHourLabel(int hour24)
        {
            int normalized = Math.Clamp(hour24, 0, 23);
            var dt = new DateTime(2026, 1, 1, normalized, 0, 0);
            return dt.ToString("h:mm tt", CultureInfo.InvariantCulture);
        }

        public async Task<int> GetPendingCountForLandlordAsync(int landlordId)
        {
            return await _db.ViewingBookings
                .CountAsync(v => v.LandlordId == landlordId && v.Status == "Pending");
        }

        public async Task<BookViewingViewModel?> GetBookViewingModelAsync(
            int accommodationId,
            int currentUserId,
            int? rescheduleBookingId = null)
        {
            Accommodation? listing = await _db.Accommodations
                .Include(a => a.University)
                .Include(a => a.Landlord)
                .FirstOrDefaultAsync(a =>
                    a.Id == accommodationId &&
                    a.ListingStatus != "Draft" &&
                    (a.IsActive || a.ListingStatus == "Full"));

            if (listing == null)
            {
                return null;
            }

            AppUser? currentUser = await _db.Users.FirstOrDefaultAsync(u => u.Id == currentUserId);
            ViewingBooking? existingToReschedule = null;

            if (rescheduleBookingId.HasValue && rescheduleBookingId.Value > 0)
            {
                existingToReschedule = await _db.ViewingBookings.FirstOrDefaultAsync(v =>
                    v.Id == rescheduleBookingId.Value &&
                    v.StudentId == currentUserId &&
                    v.AccommodationId == accommodationId &&
                    (v.Status == "Pending" || v.Status == "Confirmed"));
            }

            LandlordViewingSetting settings = await GetOrCreateSettingsObjectAsync(listing.LandlordId);
            List<string> allSlots = BuildTimeSlots(settings.StartHour, settings.EndHour);
            HashSet<string> blockedSet = ParseBlockedIsoSet(settings.BlockedDatesCsv);

            DateTime todayLocal = DateTime.Now.Date;
            DateTime horizonEnd = todayLocal.AddMonths(4);

            List<ViewingBooking> activeLandlordBookings = await _db.ViewingBookings
                .Where(v =>
                    v.LandlordId == listing.LandlordId &&
                    (v.Status == "Pending" || v.Status == "Confirmed") &&
                    v.ViewingDate >= todayLocal &&
                    v.ViewingDate <= horizonEnd &&
                    (!existingToRescheduleIdMatches(existingToReschedule, v.Id)))
                .ToListAsync();

            var takenByDate = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            foreach (var dateGroup in activeLandlordBookings.GroupBy(v => v.ViewingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))
            {
                List<string> fullSlots = dateGroup
                    .GroupBy(v => v.TimeSlot, StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() >= settings.SlotsPerHour)
                    .Select(g => allSlots.FirstOrDefault(s => s.Equals(g.Key, StringComparison.OrdinalIgnoreCase)) ?? g.Key)
                    .ToList();

                if (fullSlots.Count > 0)
                {
                    takenByDate[dateGroup.Key] = fullSlots;
                }
            }

            DateTime selectedDate = FindFirstAvailableDate(
                existingToReschedule?.ViewingDate.Date ?? todayLocal,
                todayLocal,
                settings.IsSundayOpen,
                blockedSet,
                allSlots,
                takenByDate);

            string selectedIso = selectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            takenByDate.TryGetValue(selectedIso, out List<string>? takenOnSelected);
            HashSet<string> takenOnSelectedSet = new(takenOnSelected ?? new List<string>(), StringComparer.OrdinalIgnoreCase);

            string selectedSlot = existingToReschedule != null &&
                                  allSlots.Any(s => s.Equals(existingToReschedule.TimeSlot, StringComparison.OrdinalIgnoreCase)) &&
                                  !takenOnSelectedSet.Contains(existingToReschedule.TimeSlot)
                ? allSlots.First(s => s.Equals(existingToReschedule.TimeSlot, StringComparison.OrdinalIgnoreCase))
                : (allSlots.FirstOrDefault(s => !takenOnSelectedSet.Contains(s)) ?? allSlots[0]);

            string landlordFull = listing.Landlord?.FullName ?? "Landlord";
            string landlordShort = landlordFull.EndsWith('.')
                ? landlordFull
                : AccommodationService.FormatPublicReviewerName(landlordFull);

            return new BookViewingViewModel
            {
                AccommodationId = listing.Id,
                RescheduleBookingId = existingToReschedule?.Id,
                Listing = listing,
                CoverPhotoUrl = ResolveCoverPhoto(listing),
                CampusShortName = listing.University?.ShortName ?? "Campus",
                LandlordShortName = landlordShort,
                IsLandlordVerified = listing.Landlord?.IsIdVerified ?? true,
                IsCurrentUserVerified = currentUser?.IsIdVerified ?? false,
                OpenDaysLabel = settings.IsSundayOpen ? "Monday to Sunday" : "Monday to Saturday",
                VisitLengthMinutes = settings.VisitLengthMinutes,
                SlotsPerHour = settings.SlotsPerHour,
                IsSundayOpen = settings.IsSundayOpen,
                InitialMonthIso = new DateTime(selectedDate.Year, selectedDate.Month, 1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                SelectedDateIso = selectedIso,
                SelectedDateLongLabel = selectedDate.ToString("dddd, MMM d, yyyy", CultureInfo.InvariantCulture),
                SelectedDateShortLabel = selectedDate.ToString("dddd, MMM d", CultureInfo.InvariantCulture),
                SelectedTimeSlot = selectedSlot,
                VisitorCount = existingToReschedule?.VisitorCount ?? 1,
                StudentNote = existingToReschedule?.StudentNote,
                AllTimeSlots = allSlots,
                BlockedIsoDates = blockedSet.OrderBy(d => d).ToList(),
                TakenSlotsByDate = takenByDate
            };
        }

        private static bool existingToRescheduleIdMatches(ViewingBooking? rescheduleTarget, int candidateId)
        {
            return rescheduleTarget != null && rescheduleTarget.Id == candidateId;
        }

        public async Task<(bool Success, string Message, ViewingBooking? Booking)> SubmitViewingBookingAsync(
            int studentId,
            BookViewingInputModel input)
        {
            if (input == null)
            {
                return (false, "Invalid booking submission.", null);
            }

            AppUser? student = await _db.Users.FirstOrDefaultAsync(u => u.Id == studentId);
            if (student == null)
            {
                return (false, "Account not found.", null);
            }

            if (!student.IsIdVerified)
            {
                return (false, "Please verify your ID before booking a viewing.", null);
            }

            Accommodation? listing = await _db.Accommodations
                .Include(a => a.Landlord)
                .FirstOrDefaultAsync(a => a.Id == input.AccommodationId && a.ListingStatus != "Draft");

            if (listing == null)
            {
                return (false, "Listing not found.", null);
            }

            if (listing.LandlordId == studentId)
            {
                return (false, "You cannot book a viewing on your own listing.", null);
            }

            if (!DateTime.TryParseExact(
                    input.SelectedDateIso?.Trim(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime chosenDate))
            {
                return (false, "Please select a valid date on the calendar.", null);
            }

            DateTime todayLocal = DateTime.Now.Date;
            if (chosenDate.Date < todayLocal)
            {
                return (false, "Please choose today or an upcoming date.", null);
            }

            LandlordViewingSetting settings = await GetOrCreateSettingsObjectAsync(listing.LandlordId);

            if (!settings.IsSundayOpen && chosenDate.DayOfWeek == DayOfWeek.Sunday)
            {
                return (false, "Viewings are closed on Sundays for this property.", null);
            }

            HashSet<string> blockedSet = ParseBlockedIsoSet(settings.BlockedDatesCsv);
            string chosenIso = chosenDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (blockedSet.Contains(chosenIso))
            {
                return (false, "That date is blocked by the landlord. Please pick another date.", null);
            }

            List<string> validSlots = BuildTimeSlots(settings.StartHour, settings.EndHour);
            string? canonicalSlot = validSlots
                .FirstOrDefault(s => s.Equals(input.SelectedTimeSlot?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (canonicalSlot == null)
            {
                return (false, "Please select an available time slot.", null);
            }

            int visitors = Math.Clamp(input.VisitorCount, 1, 3);
            string? cleanNote = string.IsNullOrWhiteSpace(input.StudentNote)
                ? null
                : input.StudentNote.Trim();

            if (cleanNote != null && cleanNote.Length > 400)
            {
                cleanNote = cleanNote[..400];
            }

            int? excludeId = input.RescheduleBookingId;
            int slotBookingsCount = await _db.ViewingBookings.CountAsync(v =>
                v.LandlordId == listing.LandlordId &&
                v.ViewingDate == chosenDate.Date &&
                v.TimeSlot == canonicalSlot &&
                (v.Status == "Pending" || v.Status == "Confirmed") &&
                (!excludeId.HasValue || v.Id != excludeId.Value));

            if (slotBookingsCount >= settings.SlotsPerHour)
            {
                return (false, "That time slot has just been taken. Please pick another time.", null);
            }

            DateTime nowUtc = DateTime.UtcNow;
            string studentShort = AccommodationService.FormatPublicReviewerName(student.FullName);
            string dateDisplay = chosenDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture);

            if (excludeId.HasValue && excludeId.Value > 0)
            {
                ViewingBooking? existing = await _db.ViewingBookings.FirstOrDefaultAsync(v =>
                    v.Id == excludeId.Value &&
                    v.StudentId == studentId &&
                    v.AccommodationId == listing.Id &&
                    (v.Status == "Pending" || v.Status == "Confirmed"));

                if (existing != null)
                {
                    existing.ViewingDate = chosenDate.Date;
                    existing.TimeSlot = canonicalSlot;
                    existing.VisitorCount = visitors;
                    existing.StudentNote = cleanNote;
                    existing.Status = "Pending";
                    existing.UpdatedAt = nowUtc;

                    if (listing.Landlord == null || listing.Landlord.NotifyRentalUpdates)
                    {
                        _db.Notifications.Add(new UserNotification
                        {
                            UserId = listing.LandlordId,
                            Category = "Requests",
                            IconType = "reply",
                            TimeGroup = "Today",
                            Title = $"{studentShort} requested to reschedule a viewing",
                            Body = $"{listing.Title} · {dateDisplay} at {canonicalSlot}",
                            TimeLabel = DateTime.Now.ToString("h:mm tt"),
                            ActionLabel = "View bookings",
                            ActionUrl = "/Viewings/Bookings",
                            IsRead = false,
                            CreatedAt = nowUtc
                        });
                    }

                    await _db.SaveChangesAsync();
                    return (true, $"Reschedule request sent for {dateDisplay} at {canonicalSlot}.", existing);
                }
            }

            var booking = new ViewingBooking
            {
                AccommodationId = listing.Id,
                StudentId = studentId,
                LandlordId = listing.LandlordId,
                ViewingDate = chosenDate.Date,
                TimeSlot = canonicalSlot,
                VisitorCount = visitors,
                StudentNote = cleanNote,
                Status = "Pending",
                CreatedAt = nowUtc
            };

            _db.ViewingBookings.Add(booking);

            if (listing.Landlord == null || listing.Landlord.NotifyRentalUpdates)
            {
                _db.Notifications.Add(new UserNotification
                {
                    UserId = listing.LandlordId,
                    Category = "Requests",
                    IconType = "approved",
                    TimeGroup = "Today",
                    Title = $"{studentShort} requested a viewing for {listing.Title}",
                    Body = $"{dateDisplay} · {canonicalSlot} · {(visitors == 1 ? "1 visitor" : $"{visitors} visitors")}",
                    TimeLabel = DateTime.Now.ToString("h:mm tt"),
                    ActionLabel = "View bookings",
                    ActionUrl = "/Viewings/Bookings",
                    IsRead = false,
                    CreatedAt = nowUtc
                });
            }

            await _db.SaveChangesAsync();
            return (true, $"Viewing request sent for {dateDisplay} at {canonicalSlot}.", booking);
        }

        public async Task<StudentViewingsViewModel> GetStudentViewingsAsync(int studentId, string? tab = "Upcoming")
        {
            await AutoCompletePastConfirmedBookingsAsync();

            string normalizedTab = NormalizeStudentTab(tab);

            List<ViewingBooking> all = await _db.ViewingBookings
                .Include(v => v.Accommodation)
                .Include(v => v.Landlord)
                .Where(v => v.StudentId == studentId)
                .ToListAsync();

            List<StudentViewingCardViewModel> upcoming = all
                .Where(v => v.Status == "Confirmed" || v.Status == "Pending")
                .OrderBy(v => v.ViewingDate)
                .ThenBy(v => ParseSlotSortMinutes(v.TimeSlot))
                .Select(MapToStudentCard)
                .ToList();

            List<StudentViewingCardViewModel> past = all
                .Where(v => v.Status == "Completed")
                .OrderByDescending(v => v.ViewingDate)
                .ThenByDescending(v => ParseSlotSortMinutes(v.TimeSlot))
                .Select(MapToStudentCard)
                .ToList();

            List<StudentViewingCardViewModel> cancelled = all
                .Where(v => v.Status == "Cancelled" || v.Status == "Declined")
                .OrderByDescending(v => v.UpdatedAt ?? v.CreatedAt)
                .Select(MapToStudentCard)
                .ToList();

            return new StudentViewingsViewModel
            {
                SelectedTab = normalizedTab,
                UpcomingCount = upcoming.Count,
                PastCount = past.Count,
                CancelledCount = cancelled.Count,
                UpcomingItems = upcoming,
                PastItems = past,
                CancelledItems = cancelled
            };
        }

        public async Task<LandlordBookingsViewModel> GetLandlordBookingsAsync(int landlordId, string? tab = "Upcoming")
        {
            await AutoCompletePastConfirmedBookingsAsync();

            string normalizedTab = NormalizeLandlordTab(tab);
            DateTime todayLocal = DateTime.Now.Date;
            DateTime weekEndLocal = todayLocal.AddDays(7);

            List<ViewingBooking> all = await _db.ViewingBookings
                .Include(v => v.Accommodation)
                .Include(v => v.Student)
                .Where(v => v.LandlordId == landlordId)
                .ToListAsync();

            List<ViewingBooking> pendingRaw = all
                .Where(v => v.Status == "Pending")
                .OrderBy(v => v.ViewingDate)
                .ThenBy(v => ParseSlotSortMinutes(v.TimeSlot))
                .ToList();

            List<ViewingBooking> confirmedRaw = all
                .Where(v => v.Status == "Confirmed")
                .OrderBy(v => v.ViewingDate)
                .ThenBy(v => ParseSlotSortMinutes(v.TimeSlot))
                .ToList();

            List<ViewingBooking> pastRaw = all
                .Where(v => v.Status == "Completed")
                .OrderByDescending(v => v.ViewingDate)
                .ThenByDescending(v => ParseSlotSortMinutes(v.TimeSlot))
                .ToList();

            List<ViewingBooking> declinedRaw = all
                .Where(v => v.Status == "Declined" || v.Status == "Cancelled")
                .OrderByDescending(v => v.UpdatedAt ?? v.CreatedAt)
                .ToList();

            int confirmedThisWeek = confirmedRaw.Count(v =>
                v.ViewingDate.Date >= todayLocal &&
                v.ViewingDate.Date <= weekEndLocal);

            int completedThisMonth = pastRaw.Count(v =>
                v.ViewingDate.Year == todayLocal.Year &&
                v.ViewingDate.Month == todayLocal.Month);

            LandlordViewingSetting settings = await GetOrCreateSettingsObjectAsync(landlordId);
            LandlordViewingHoursViewModel hoursVm = MapViewingHoursViewModel(settings);

            return new LandlordBookingsViewModel
            {
                WaitingCount = pendingRaw.Count,
                ConfirmedThisWeekCount = confirmedThisWeek,
                CompletedThisMonthCount = completedThisMonth,
                SelectedTab = normalizedTab,
                UpcomingCount = pendingRaw.Count + confirmedRaw.Count,
                PastCount = pastRaw.Count,
                DeclinedCount = declinedRaw.Count,
                PendingItems = pendingRaw.Select(MapToLandlordCard).ToList(),
                ConfirmedItems = confirmedRaw.Select(MapToLandlordCard).ToList(),
                PastItems = pastRaw.Select(MapToLandlordCard).ToList(),
                DeclinedItems = declinedRaw.Select(MapToLandlordCard).ToList(),
                ViewingHours = hoursVm
            };
        }

        public async Task<(bool Success, string Message)> ConfirmBookingAsync(int landlordId, int bookingId)
        {
            ViewingBooking? booking = await _db.ViewingBookings
                .Include(v => v.Accommodation)
                .Include(v => v.Student)
                .FirstOrDefaultAsync(v => v.Id == bookingId && v.LandlordId == landlordId);

            if (booking == null)
            {
                return (false, "Booking request not found.");
            }

            if (booking.Status != "Pending")
            {
                return (false, "This booking request has already been processed.");
            }

            DateTime nowUtc = DateTime.UtcNow;
            booking.Status = "Confirmed";
            booking.UpdatedAt = nowUtc;

            string listingTitle = booking.Accommodation?.Title ?? "your selected place";
            string dateLabel = booking.ViewingDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture);

            if (booking.Student == null || booking.Student.NotifyRentalUpdates)
            {
                _db.Notifications.Add(new UserNotification
                {
                    UserId = booking.StudentId,
                    Category = "Requests",
                    IconType = "approved",
                    TimeGroup = "Today",
                    Title = $"Your viewing at {listingTitle} is confirmed",
                    Body = $"{dateLabel} · {booking.TimeSlot} · Bring a valid ID.",
                    TimeLabel = DateTime.Now.ToString("h:mm tt"),
                    ActionLabel = "My viewings",
                    ActionUrl = "/Viewings",
                    IsRead = false,
                    CreatedAt = nowUtc
                });
            }

            await _db.SaveChangesAsync();

            string studentShort = AccommodationService.FormatPublicReviewerName(booking.Student?.FullName ?? "Student");
            return (true, $"Confirmed {studentShort}'s viewing on {dateLabel} at {booking.TimeSlot}.");
        }

        public async Task<(bool Success, string Message)> DeclineBookingAsync(int landlordId, int bookingId)
        {
            ViewingBooking? booking = await _db.ViewingBookings
                .Include(v => v.Accommodation)
                .Include(v => v.Student)
                .FirstOrDefaultAsync(v => v.Id == bookingId && v.LandlordId == landlordId);

            if (booking == null)
            {
                return (false, "Booking request not found.");
            }

            if (booking.Status != "Pending")
            {
                return (false, "This booking request has already been processed.");
            }

            DateTime nowUtc = DateTime.UtcNow;
            booking.Status = "Declined";
            booking.UpdatedAt = nowUtc;

            string listingTitle = booking.Accommodation?.Title ?? "the listing";
            string dateLabel = booking.ViewingDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture);

            if (booking.Student == null || booking.Student.NotifyRentalUpdates)
            {
                _db.Notifications.Add(new UserNotification
                {
                    UserId = booking.StudentId,
                    Category = "Requests",
                    IconType = "reply",
                    TimeGroup = "Today",
                    Title = $"Viewing request declined for {listingTitle}",
                    Body = $"{dateLabel} · {booking.TimeSlot} was unavailable. You may pick another schedule.",
                    TimeLabel = DateTime.Now.ToString("h:mm tt"),
                    ActionLabel = "Book another time",
                    ActionUrl = $"/Viewings/Book/{booking.AccommodationId}",
                    IsRead = false,
                    CreatedAt = nowUtc
                });
            }

            await _db.SaveChangesAsync();

            string studentShort = AccommodationService.FormatPublicReviewerName(booking.Student?.FullName ?? "Student");
            return (true, $"Declined {studentShort}'s viewing request.");
        }

        public async Task<(bool Success, string Message)> CancelBookingAsync(int userId, int bookingId, bool isLandlord)
        {
            ViewingBooking? booking = await _db.ViewingBookings
                .Include(v => v.Accommodation)
                .Include(v => v.Student)
                .Include(v => v.Landlord)
                .FirstOrDefaultAsync(v =>
                    v.Id == bookingId &&
                    (isLandlord ? v.LandlordId == userId : v.StudentId == userId));

            if (booking == null)
            {
                return (false, "Viewing not found.");
            }

            if (booking.Status == "Cancelled" || booking.Status == "Declined" || booking.Status == "Completed")
            {
                return (false, "This viewing can no longer be cancelled.");
            }

            DateTime nowUtc = DateTime.UtcNow;
            booking.Status = "Cancelled";
            booking.UpdatedAt = nowUtc;

            string listingTitle = booking.Accommodation?.Title ?? "listing";
            string dateLabel = booking.ViewingDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture);

            if (isLandlord)
            {
                if (booking.Student == null || booking.Student.NotifyRentalUpdates)
                {
                    _db.Notifications.Add(new UserNotification
                    {
                        UserId = booking.StudentId,
                        Category = "Requests",
                        IconType = "reply",
                        TimeGroup = "Today",
                        Title = $"Viewing cancelled for {listingTitle}",
                        Body = $"{dateLabel} · {booking.TimeSlot} was cancelled by the landlord.",
                        TimeLabel = DateTime.Now.ToString("h:mm tt"),
                        ActionLabel = "My viewings",
                        ActionUrl = "/Viewings?tab=Cancelled",
                        IsRead = false,
                        CreatedAt = nowUtc
                    });
                }
            }
            else
            {
                string studentShort = AccommodationService.FormatPublicReviewerName(booking.Student?.FullName ?? "Student");
                if (booking.Landlord == null || booking.Landlord.NotifyRentalUpdates)
                {
                    _db.Notifications.Add(new UserNotification
                    {
                        UserId = booking.LandlordId,
                        Category = "Requests",
                        IconType = "reply",
                        TimeGroup = "Today",
                        Title = $"{studentShort} cancelled a viewing",
                        Body = $"{listingTitle} · {dateLabel} at {booking.TimeSlot}",
                        TimeLabel = DateTime.Now.ToString("h:mm tt"),
                        ActionLabel = "View bookings",
                        ActionUrl = "/Viewings/Bookings",
                        IsRead = false,
                        CreatedAt = nowUtc
                    });
                }
            }

            await _db.SaveChangesAsync();
            return (true, "Viewing has been cancelled.");
        }

        public async Task<(bool Success, string Message)> RescheduleByLandlordAsync(
            int landlordId,
            int bookingId,
            string newDateIso,
            string newTimeSlot)
        {
            ViewingBooking? booking = await _db.ViewingBookings
                .Include(v => v.Accommodation)
                .Include(v => v.Student)
                .FirstOrDefaultAsync(v => v.Id == bookingId && v.LandlordId == landlordId);

            if (booking == null)
            {
                return (false, "Viewing not found.");
            }

            if (!DateTime.TryParseExact(
                    newDateIso?.Trim(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsedDate) ||
                parsedDate.Date < DateTime.Now.Date)
            {
                return (false, "Please choose today or an upcoming date.");
            }

            if (string.IsNullOrWhiteSpace(newTimeSlot))
            {
                return (false, "Please select a valid time slot.");
            }

            DateTime nowUtc = DateTime.UtcNow;
            booking.ViewingDate = parsedDate.Date;
            booking.TimeSlot = newTimeSlot.Trim();
            booking.Status = "Confirmed";
            booking.UpdatedAt = nowUtc;

            string listingTitle = booking.Accommodation?.Title ?? "listing";
            string dateLabel = parsedDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture);

            if (booking.Student == null || booking.Student.NotifyRentalUpdates)
            {
                _db.Notifications.Add(new UserNotification
                {
                    UserId = booking.StudentId,
                    Category = "Requests",
                    IconType = "approved",
                    TimeGroup = "Today",
                    Title = $"Viewing rescheduled for {listingTitle}",
                    Body = $"New schedule: {dateLabel} at {booking.TimeSlot}",
                    TimeLabel = DateTime.Now.ToString("h:mm tt"),
                    ActionLabel = "My viewings",
                    ActionUrl = "/Viewings",
                    IsRead = false,
                    CreatedAt = nowUtc
                });
            }

            await _db.SaveChangesAsync();
            return (true, $"Rescheduled viewing to {dateLabel} at {booking.TimeSlot}.");
        }

        public async Task<(bool Success, string Message)> UpdateViewingHoursAsync(
            int landlordId,
            int startHour,
            int endHour,
            bool isSundayOpen,
            int visitLengthMinutes,
            int slotsPerHour)
        {
            if (startHour < 6 || endHour > 21 || startHour >= endHour)
            {
                return (false, "Closing hour must be later than opening hour (between 6:00 AM and 9:00 PM).");
            }

            int safeVisitLength = Math.Clamp(visitLengthMinutes, 15, 120);
            int safeSlots = Math.Clamp(slotsPerHour, 1, 5);

            LandlordViewingSetting? setting = await _db.LandlordViewingSettings
                .FirstOrDefaultAsync(s => s.LandlordId == landlordId);

            if (setting == null)
            {
                setting = new LandlordViewingSetting { LandlordId = landlordId };
                _db.LandlordViewingSettings.Add(setting);
            }

            setting.StartHour = startHour;
            setting.EndHour = endHour;
            setting.IsSundayOpen = isSundayOpen;
            setting.VisitLengthMinutes = safeVisitLength;
            setting.SlotsPerHour = safeSlots;

            await _db.SaveChangesAsync();
            return (true, "Your viewing hours have been updated.");
        }

        public async Task<(bool Success, string Message)> AddBlockedDateAsync(int landlordId, string blockedDateIso)
        {
            if (!DateTime.TryParseExact(
                    blockedDateIso?.Trim(),
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsedDate))
            {
                return (false, "Please choose a valid date to block.");
            }

            LandlordViewingSetting? setting = await _db.LandlordViewingSettings
                .FirstOrDefaultAsync(s => s.LandlordId == landlordId);

            if (setting == null)
            {
                setting = new LandlordViewingSetting { LandlordId = landlordId };
                _db.LandlordViewingSettings.Add(setting);
            }

            HashSet<string> blockedSet = ParseBlockedIsoSet(setting.BlockedDatesCsv);
            string iso = parsedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            blockedSet.Add(iso);

            setting.BlockedDatesCsv = string.Join(",", blockedSet.OrderBy(d => d));
            await _db.SaveChangesAsync();

            return (true, $"Blocked {parsedDate.ToString("MMM d, yyyy", CultureInfo.InvariantCulture)} from student bookings.");
        }

        public async Task<(bool Success, string Message)> RemoveBlockedDateAsync(int landlordId, string blockedDateIso)
        {
            LandlordViewingSetting? setting = await _db.LandlordViewingSettings
                .FirstOrDefaultAsync(s => s.LandlordId == landlordId);

            if (setting == null || string.IsNullOrWhiteSpace(setting.BlockedDatesCsv))
            {
                return (true, "Blocked date removed.");
            }

            HashSet<string> blockedSet = ParseBlockedIsoSet(setting.BlockedDatesCsv);
            blockedSet.Remove((blockedDateIso ?? string.Empty).Trim());

            setting.BlockedDatesCsv = blockedSet.Count == 0
                ? null
                : string.Join(",", blockedSet.OrderBy(d => d));

            await _db.SaveChangesAsync();
            return (true, "Unblocked selected date.");
        }

        public async Task<int?> OpenConversationForBookingAsync(int currentUserId, int bookingId)
        {
            ViewingBooking? booking = await _db.ViewingBookings
                .FirstOrDefaultAsync(v =>
                    v.Id == bookingId &&
                    (v.StudentId == currentUserId || v.LandlordId == currentUserId));

            if (booking == null)
            {
                return null;
            }

            Conversation? existing = await _db.Conversations.FirstOrDefaultAsync(c =>
                c.StudentId == booking.StudentId &&
                c.LandlordId == booking.LandlordId &&
                (c.AccommodationId == booking.AccommodationId || c.AccommodationId == null));

            if (existing != null)
            {
                if (!existing.AccommodationId.HasValue)
                {
                    existing.AccommodationId = booking.AccommodationId;
                    await _db.SaveChangesAsync();
                }

                return existing.Id;
            }

            var created = new Conversation
            {
                StudentId = booking.StudentId,
                LandlordId = booking.LandlordId,
                AccommodationId = booking.AccommodationId,
                LastMessageAt = DateTime.UtcNow
            };

            _db.Conversations.Add(created);
            await _db.SaveChangesAsync();
            return created.Id;
        }

        private async Task AutoCompletePastConfirmedBookingsAsync()
        {
            DateTime todayLocal = DateTime.Now.Date;
            List<ViewingBooking> pastConfirmed = await _db.ViewingBookings
                .Where(v => v.Status == "Confirmed" && v.ViewingDate < todayLocal)
                .ToListAsync();

            if (pastConfirmed.Count > 0)
            {
                DateTime nowUtc = DateTime.UtcNow;
                foreach (ViewingBooking item in pastConfirmed)
                {
                    item.Status = "Completed";
                    item.UpdatedAt = nowUtc;
                }

                await _db.SaveChangesAsync();
            }
        }

        private async Task<LandlordViewingSetting> GetOrCreateSettingsObjectAsync(int landlordId)
        {
            LandlordViewingSetting? existing = await _db.LandlordViewingSettings
                .FirstOrDefaultAsync(s => s.LandlordId == landlordId);

            return existing ?? new LandlordViewingSetting
            {
                LandlordId = landlordId,
                StartHour = 9,
                EndHour = 17,
                IsSundayOpen = false,
                VisitLengthMinutes = 30,
                SlotsPerHour = 1
            };
        }

        private static LandlordViewingHoursViewModel MapViewingHoursViewModel(LandlordViewingSetting setting)
        {
            string weekdayRange = $"{FormatHourLabel(setting.StartHour)} – {FormatHourLabel(setting.EndHour)}";
            List<BlockedDateItemViewModel> blockedItems = new();

            foreach (string iso in ParseBlockedIsoSet(setting.BlockedDatesCsv).OrderBy(x => x))
            {
                if (DateTime.TryParseExact(iso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                {
                    blockedItems.Add(new BlockedDateItemViewModel
                    {
                        IsoDate = iso,
                        DisplayLabel = dt.ToString("MMM d", CultureInfo.InvariantCulture)
                    });
                }
            }

            return new LandlordViewingHoursViewModel
            {
                StartHour = setting.StartHour,
                EndHour = setting.EndHour,
                WeekdayHoursLabel = weekdayRange,
                IsSundayOpen = setting.IsSundayOpen,
                SundayHoursLabel = setting.IsSundayOpen ? weekdayRange : "Closed",
                VisitLengthMinutes = setting.VisitLengthMinutes,
                SlotsPerHour = setting.SlotsPerHour,
                BlockedDates = blockedItems,
                BlockedDatesSummary = blockedItems.Count == 0
                    ? "None"
                    : string.Join(", ", blockedItems.Select(b => b.DisplayLabel)),
                AvailableTimeSlots = BuildTimeSlots(setting.StartHour, setting.EndHour)
            };
        }

        private static StudentViewingCardViewModel MapToStudentCard(ViewingBooking v)
        {
            string landlordFull = v.Landlord?.FullName ?? "Landlord";
            string landlordShort = landlordFull.EndsWith('.')
                ? landlordFull
                : AccommodationService.FormatPublicReviewerName(landlordFull);

            return new StudentViewingCardViewModel
            {
                BookingId = v.Id,
                AccommodationId = v.AccommodationId,
                AccommodationTitle = v.Accommodation?.Title ?? "Listing",
                CoverPhotoUrl = v.Accommodation != null ? ResolveCoverPhoto(v.Accommodation) : null,
                MonthAbbr = v.ViewingDate.ToString("MMM", CultureInfo.InvariantCulture).ToUpperInvariant(),
                DayNumber = v.ViewingDate.Day.ToString(CultureInfo.InvariantCulture),
                DayOfWeekShort = v.ViewingDate.ToString("ddd", CultureInfo.InvariantCulture),
                TimeSlot = v.TimeSlot,
                VisitorCount = v.VisitorCount,
                LandlordShortName = landlordShort,
                IsLandlordVerified = v.Landlord?.IsIdVerified ?? true,
                Status = v.Status,
                StudentNote = v.StudentNote
            };
        }

        private static LandlordBookingCardViewModel MapToLandlordCard(ViewingBooking v)
        {
            string studentFull = v.Student?.FullName ?? "Student";
            string studentShort = studentFull.EndsWith('.')
                ? studentFull
                : AccommodationService.FormatPublicReviewerName(studentFull);

            return new LandlordBookingCardViewModel
            {
                BookingId = v.Id,
                AccommodationId = v.AccommodationId,
                AccommodationTitle = v.Accommodation?.Title ?? "Listing",
                StudentId = v.StudentId,
                StudentPublicName = studentShort,
                StudentInitials = MessagingService.ComputeInitials(studentFull),
                StudentIsVerified = v.Student?.IsIdVerified ?? false,
                DateIso = v.ViewingDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                DateLabel = v.ViewingDate.ToString("ddd, MMM d", CultureInfo.InvariantCulture),
                TimeSlot = v.TimeSlot,
                VisitorCount = v.VisitorCount,
                StudentNote = v.StudentNote,
                Status = v.Status
            };
        }

        private static DateTime FindFirstAvailableDate(
            DateTime preferredStart,
            DateTime todayLocal,
            bool isSundayOpen,
            HashSet<string> blockedIsoSet,
            List<string> allSlots,
            Dictionary<string, List<string>> takenByDate)
        {
            DateTime start = preferredStart < todayLocal ? todayLocal : preferredStart;

            for (int offset = 0; offset < 60; offset++)
            {
                DateTime candidate = start.AddDays(offset);
                if (!isSundayOpen && candidate.DayOfWeek == DayOfWeek.Sunday)
                {
                    continue;
                }

                string iso = candidate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (blockedIsoSet.Contains(iso))
                {
                    continue;
                }

                if (takenByDate.TryGetValue(iso, out List<string>? taken) && taken.Count >= allSlots.Count)
                {
                    continue;
                }

                return candidate;
            }

            return start;
        }

        private static HashSet<string> ParseBlockedIsoSet(string? csv)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(csv))
            {
                return set;
            }

            foreach (string part in csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (DateTime.TryParseExact(part, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
                {
                    set.Add(dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                }
            }

            return set;
        }

        private static string? ResolveCoverPhoto(Accommodation acc)
        {
            string? firstFromCsv = (acc.PhotoUrlsCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .FirstOrDefault(u => u.StartsWith('/') || u.StartsWith("http", StringComparison.OrdinalIgnoreCase));

            return !string.IsNullOrWhiteSpace(firstFromCsv) ? firstFromCsv : acc.ImageUrl;
        }

        private static int ParseSlotSortMinutes(string slot)
        {
            if (DateTime.TryParseExact(
                    slot?.Trim(),
                    "h:mm tt",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime dt))
            {
                return (dt.Hour * 60) + dt.Minute;
            }

            return 0;
        }

        private static string NormalizeStudentTab(string? tab)
        {
            if (string.Equals(tab, "Past", StringComparison.OrdinalIgnoreCase)) return "Past";
            if (string.Equals(tab, "Cancelled", StringComparison.OrdinalIgnoreCase)) return "Cancelled";
            return "Upcoming";
        }

        private static string NormalizeLandlordTab(string? tab)
        {
            if (string.Equals(tab, "Past", StringComparison.OrdinalIgnoreCase)) return "Past";
            if (string.Equals(tab, "Declined", StringComparison.OrdinalIgnoreCase)) return "Declined";
            return "Upcoming";
        }
    }
}