using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class ListingDetailsViewModel
    {
        public Accommodation Listing { get; set; } = null!;
        public List<string> Amenities { get; set; } = new();
        public List<TenantReview> Reviews { get; set; } = new();
        public string ReviewSort { get; set; } = "Newest";
        public Dictionary<int, int> StarCounts { get; set; } = new();
        public bool IsSaved { get; set; }
        public bool IsCurrentUserVerified { get; set; }
        public bool HasPendingRentRequest { get; set; }
        public bool HasApprovedRentRequest { get; set; }
        public string LandlordInitials { get; set; } = string.Empty;

        public double GetStarPercentage(int star)
        {
            int total = Math.Max(1, Listing.ReviewCount > 0 ? Listing.ReviewCount : StarCounts.Values.Sum());
            return StarCounts.TryGetValue(star, out int count)
                ? Math.Min(100.0, (count * 100.0) / total)
                : 0.0;
        }
    }
}