namespace Dormasa.Web.ViewModels
{
    public class VerificationQueueItemViewModel
    {
        public int VerificationId { get; set; }
        public int UserId { get; set; }
        public string Initials { get; set; } = string.Empty;
        public string ApplicantShortName { get; set; } = string.Empty;
        public string ApplicantFullName { get; set; } = string.Empty;
        public string ApplicantEmail { get; set; } = string.Empty;
        public string Role { get; set; } = "Student";
        public string IdType { get; set; } = string.Empty;
        public bool IsResubmitted { get; set; }
        public string SubmittedLabel { get; set; } = string.Empty;
        public DateTime SubmittedAtUtc { get; set; }
        public string Status { get; set; } = "Pending";
        public string FrontFileName { get; set; } = string.Empty;
        public string BackFileName { get; set; } = string.Empty;
        public string SelfieFileName { get; set; } = string.Empty;
        public string? RejectionReason { get; set; }
    }

    public class AdminVerificationQueueViewModel
    {
        public int PendingCount { get; set; }
        public int ApprovedTodayCount { get; set; }
        public int RejectedTodayCount { get; set; }

        public int TotalApprovedCount { get; set; }
        public int TotalRejectedCount { get; set; }

        public string SelectedStatus { get; set; } = "Pending";
        public string SelectedRole { get; set; } = string.Empty;
        public string SearchQuery { get; set; } = string.Empty;

        public List<VerificationQueueItemViewModel> Items { get; set; } = new();
    }
}