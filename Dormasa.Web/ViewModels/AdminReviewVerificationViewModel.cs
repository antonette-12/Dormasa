namespace Dormasa.Web.ViewModels
{
    public class AdminReviewVerificationViewModel
    {
        public int VerificationId { get; set; }
        public int UserId { get; set; }

        public string ApplicantShortName { get; set; } = string.Empty;
        public string ApplicantFullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string MobileNumber { get; set; } = string.Empty;
        public string IdType { get; set; } = string.Empty;
        public string Role { get; set; } = "Student";

        public string Status { get; set; } = "Pending";
        public bool IsResubmitted { get; set; }
        public string SubmittedLabel { get; set; } = string.Empty;

        public string FrontFilePath { get; set; } = string.Empty;
        public string BackFilePath { get; set; } = string.Empty;
        public string SelfieFilePath { get; set; } = string.Empty;

        public bool HasRealFrontImage { get; set; }
        public bool HasRealBackImage { get; set; }
        public bool HasRealSelfieImage { get; set; }

        public string? RejectionReason { get; set; }
    }
}