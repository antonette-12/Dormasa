using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class SavedPlaceCardViewModel
    {
        public Accommodation Listing { get; set; } = null!;
        public DateTime SavedAt { get; set; }
        public string SavedDateLabel { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
    }

    public class SavedPlacesViewModel
    {
        public int TotalSavedCount { get; set; }
        public int AvailableCount { get; set; }
        public int FullCount { get; set; }

        public string SelectedStatus { get; set; } = "All";
        public string SortBy { get; set; } = "Recent";

        public List<SavedPlaceCardViewModel> Items { get; set; } = new();
    }
}