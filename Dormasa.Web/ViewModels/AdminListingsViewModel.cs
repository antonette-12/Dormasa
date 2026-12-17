using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class AdminListingItemViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string AccommodationType { get; set; } = string.Empty;
        public string DormType { get; set; } = string.Empty;
        public string? CoverPhotoUrl { get; set; }

        public string LandlordShortName { get; set; } = string.Empty;
        public bool IsLandlordVerified { get; set; }

        public string UniversityShortName { get; set; } = string.Empty;
        public decimal MonthlyRent { get; set; }

        public int AvailableSlots { get; set; }
        public int TotalSlots { get; set; }
        public string SlotsLabel { get; set; } = string.Empty;

        public decimal AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public string RatingLabel { get; set; } = string.Empty;

        public string EffectiveStatus { get; set; } = "Active";
        public bool IsReported { get; set; }
        public string? ReportReason { get; set; }
        public string? ReportedByName { get; set; }
        public string? ReportedWhenLabel { get; set; }
    }

    public class AdminListingsViewModel
    {
        public int TotalAllCount { get; set; }
        public int ActiveCount { get; set; }
        public int FullCount { get; set; }
        public int DraftCount { get; set; }
        public int ReportedCount { get; set; }
        public int PausedCount { get; set; }

        public string SelectedStatus { get; set; } = "All";
        public int? SelectedUniversityId { get; set; }
        public string SelectedType { get; set; } = string.Empty;
        public string SearchQuery { get; set; } = string.Empty;

        public List<University> Universities { get; set; } = new();

        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 6;
        public int TotalFilteredCount { get; set; }
        public int TotalPages { get; set; }
        public int ShowingFrom { get; set; }
        public int ShowingTo { get; set; }

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;

        public List<AdminListingItemViewModel> Items { get; set; } = new();
    }
}