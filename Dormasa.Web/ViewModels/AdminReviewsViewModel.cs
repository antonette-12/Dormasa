namespace Dormasa.Web.ViewModels
{
    public class AdminReviewItemViewModel
    {
        public int Id { get; set; }
        public int AccommodationId { get; set; }
        public string ListingTitle { get; set; } = string.Empty;

        public string ReviewerName { get; set; } = string.Empty;
        public string Initials { get; set; } = string.Empty;
        public string StayPeriodLabel { get; set; } = string.Empty;
        public string DateLabel { get; set; } = string.Empty;

        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;

        public string ModerationStatus { get; set; } = "Published";
        public string? ReportSummary { get; set; }
        public string? RemovalReason { get; set; }
        public string? RemovalNote { get; set; }
    }

    public class AdminReviewsViewModel
    {
        public int TotalReviewsCount { get; set; }
        public decimal AverageRating { get; set; }
        public int ReportedCount { get; set; }
        public int RemovedThisMonthCount { get; set; }
        public int TotalRemovedCount { get; set; }

        public string SelectedStatus { get; set; } = "All";
        public int? SelectedRating { get; set; }
        public string SearchQuery { get; set; } = string.Empty;

        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 6;
        public int TotalFilteredCount { get; set; }
        public int TotalPages { get; set; }
        public int ShowingFrom { get; set; }
        public int ShowingTo { get; set; }

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;

        public List<AdminReviewItemViewModel> Items { get; set; } = new();
    }
}