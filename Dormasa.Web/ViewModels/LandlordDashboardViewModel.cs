using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class RentalRequestItem
    {
        public int RequestId { get; set; }
        public int StudentId { get; set; }
        public string StudentPublicName { get; set; } = string.Empty;
        public string StudentInitials { get; set; } = string.Empty;
        public bool StudentIsVerified { get; set; }
        public int AccommodationId { get; set; }
        public string AccommodationTitle { get; set; } = string.Empty;
        public string MoveInLabel { get; set; } = "Jan 2027";
    }

    public class LandlordDashboardViewModel
    {
        public string FirstName { get; set; } = string.Empty;
        public bool IsLandlordVerified { get; set; } = true;
        public int ActiveListingsCount { get; set; }
        public int OpenRequestsCount { get; set; }
        public int UnreadMessagesCount { get; set; }
        public decimal OverallAverageRating { get; set; }
        public List<RentalRequestItem> PendingRequests { get; set; } = new();
        public List<Accommodation> Listings { get; set; } = new();
    }
}