using System.ComponentModel.DataAnnotations;
using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class BookViewingInputModel
    {
        [Required]
        public int AccommodationId { get; set; }

        public int? RescheduleBookingId { get; set; }

        [Required(ErrorMessage = "Please choose an available date.")]
        public string SelectedDateIso { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a time slot.")]
        public string SelectedTimeSlot { get; set; } = string.Empty;

        [Range(1, 3, ErrorMessage = "You can bring 1 to 3 visitors.")]
        public int VisitorCount { get; set; } = 1;

        [StringLength(400)]
        public string? StudentNote { get; set; }
    }

    public class BookViewingViewModel
    {
        public int AccommodationId { get; set; }
        public int? RescheduleBookingId { get; set; }

        public Accommodation Listing { get; set; } = null!;
        public string? CoverPhotoUrl { get; set; }
        public string CampusShortName { get; set; } = string.Empty;
        public string LandlordShortName { get; set; } = string.Empty;
        public bool IsLandlordVerified { get; set; }
        public bool IsCurrentUserVerified { get; set; }

        public string OpenDaysLabel { get; set; } = "Monday to Saturday";
        public int VisitLengthMinutes { get; set; } = 30;
        public int SlotsPerHour { get; set; } = 1;
        public bool IsSundayOpen { get; set; }

        public string InitialMonthIso { get; set; } = string.Empty;
        public string SelectedDateIso { get; set; } = string.Empty;
        public string SelectedDateLongLabel { get; set; } = string.Empty;
        public string SelectedDateShortLabel { get; set; } = string.Empty;
        public string SelectedTimeSlot { get; set; } = string.Empty;
        public int VisitorCount { get; set; } = 1;
        public string? StudentNote { get; set; }

        public List<string> AllTimeSlots { get; set; } = new();
        public List<string> BlockedIsoDates { get; set; } = new();
        public Dictionary<string, List<string>> TakenSlotsByDate { get; set; } = new();
    }

    public class StudentViewingCardViewModel
    {
        public int BookingId { get; set; }
        public int AccommodationId { get; set; }
        public string AccommodationTitle { get; set; } = string.Empty;
        public string? CoverPhotoUrl { get; set; }

        public string MonthAbbr { get; set; } = string.Empty;
        public string DayNumber { get; set; } = string.Empty;
        public string DayOfWeekShort { get; set; } = string.Empty;

        public string TimeSlot { get; set; } = string.Empty;
        public int VisitorCount { get; set; } = 1;
        public string VisitorLabel => VisitorCount == 1 ? "1 visitor" : $"{VisitorCount} visitors";

        public string LandlordShortName { get; set; } = string.Empty;
        public bool IsLandlordVerified { get; set; }
        public string Status { get; set; } = "Pending";
        public string? StudentNote { get; set; }
    }

    public class StudentViewingsViewModel
    {
        public string SelectedTab { get; set; } = "Upcoming";

        public int UpcomingCount { get; set; }
        public int PastCount { get; set; }
        public int CancelledCount { get; set; }

        public List<StudentViewingCardViewModel> UpcomingItems { get; set; } = new();
        public List<StudentViewingCardViewModel> PastItems { get; set; } = new();
        public List<StudentViewingCardViewModel> CancelledItems { get; set; } = new();
    }

    public class LandlordBookingCardViewModel
    {
        public int BookingId { get; set; }
        public int AccommodationId { get; set; }
        public string AccommodationTitle { get; set; } = string.Empty;

        public int StudentId { get; set; }
        public string StudentPublicName { get; set; } = string.Empty;
        public string StudentInitials { get; set; } = string.Empty;
        public bool StudentIsVerified { get; set; }

        public string DateIso { get; set; } = string.Empty;
        public string DateLabel { get; set; } = string.Empty;
        public string TimeSlot { get; set; } = string.Empty;
        public int VisitorCount { get; set; } = 1;
        public string VisitorLabel => VisitorCount == 1 ? "1 visitor" : $"{VisitorCount} visitors";

        public string? StudentNote { get; set; }
        public string Status { get; set; } = "Pending";
    }

    public class BlockedDateItemViewModel
    {
        public string IsoDate { get; set; } = string.Empty;
        public string DisplayLabel { get; set; } = string.Empty;
    }

    public class LandlordViewingHoursViewModel
    {
        public int StartHour { get; set; } = 9;
        public int EndHour { get; set; } = 17;
        public string WeekdayHoursLabel { get; set; } = "9:00 AM – 5:00 PM";

        public bool IsSundayOpen { get; set; }
        public string SundayHoursLabel { get; set; } = "Closed";

        public int VisitLengthMinutes { get; set; } = 30;
        public string VisitLengthLabel => $"About {VisitLengthMinutes} minutes";

        public int SlotsPerHour { get; set; } = 1;
        public string SlotsPerHourLabel => SlotsPerHour == 1 ? "1 viewing" : $"{SlotsPerHour} viewings";

        public List<BlockedDateItemViewModel> BlockedDates { get; set; } = new();
        public string BlockedDatesSummary { get; set; } = "None";
        public List<string> AvailableTimeSlots { get; set; } = new();
    }

    public class LandlordBookingsViewModel
    {
        public int WaitingCount { get; set; }
        public int ConfirmedThisWeekCount { get; set; }
        public int CompletedThisMonthCount { get; set; }

        public string SelectedTab { get; set; } = "Upcoming";
        public int UpcomingCount { get; set; }
        public int PastCount { get; set; }
        public int DeclinedCount { get; set; }

        public List<LandlordBookingCardViewModel> PendingItems { get; set; } = new();
        public List<LandlordBookingCardViewModel> ConfirmedItems { get; set; } = new();
        public List<LandlordBookingCardViewModel> PastItems { get; set; } = new();
        public List<LandlordBookingCardViewModel> DeclinedItems { get; set; } = new();

        public LandlordViewingHoursViewModel ViewingHours { get; set; } = new();
    }
}