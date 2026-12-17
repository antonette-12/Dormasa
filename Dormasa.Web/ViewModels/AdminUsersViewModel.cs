namespace Dormasa.Web.ViewModels
{
    public class AdminUserRowViewModel
    {
        public int UserId { get; set; }
        public string Initials { get; set; } = string.Empty;
        public string ShortName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string MobileNumber { get; set; } = string.Empty;
        public string? ProfilePhotoUrl { get; set; }

        public string Role { get; set; } = "Student";
        public string VerificationStatus { get; set; } = "Unverified";
        public int? LatestVerificationId { get; set; }

        public string JoinedLabel { get; set; } = string.Empty;
        public string ActivityLabel { get; set; } = string.Empty;

        public string AccountStatus { get; set; } = "Active";
        public string? SuspensionReason { get; set; }
        public string? AdminInternalNote { get; set; }
    }

    public class AdminUsersViewModel
    {
        public int TotalUsersCount { get; set; }
        public int StudentsCount { get; set; }
        public int LandlordsCount { get; set; }
        public int VerifiedCount { get; set; }
        public int SuspendedCount { get; set; }

        public string SelectedTab { get; set; } = "All";
        public string SelectedVerification { get; set; } = string.Empty;
        public string SearchQuery { get; set; } = string.Empty;

        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 6;
        public int TotalFilteredCount { get; set; }
        public int TotalPages { get; set; }
        public int ShowingFrom { get; set; }
        public int ShowingTo { get; set; }

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;

        public List<AdminUserRowViewModel> Items { get; set; } = new();
    }
}