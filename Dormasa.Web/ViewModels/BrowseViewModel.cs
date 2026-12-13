using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class BrowseViewModel
    {
        public string? SearchQuery { get; set; }
        public int? UniversityId { get; set; }
        public List<string> Types { get; set; } = new();
        public List<string> DormTypes { get; set; } = new();
        public List<string> RoomTypes { get; set; } = new();
        public decimal? MinBudget { get; set; }
        public decimal? MaxBudget { get; set; }
        public decimal? MinRating { get; set; }
        public string SortBy { get; set; } = "Recommended";

        public List<University> Universities { get; set; } = new();
        public List<Accommodation> Listings { get; set; } = new();
        public HashSet<int> SavedAccommodationIds { get; set; } = new();
        public string ActiveCampusName { get; set; } = "PUP Sta. Mesa";

        public int TotalCount => Listings.Count;
    }
}