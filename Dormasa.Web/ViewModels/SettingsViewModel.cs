using System.ComponentModel.DataAnnotations;
using Dormasa.Web.Models;
using Microsoft.AspNetCore.Http;

namespace Dormasa.Web.ViewModels
{
    public class UpdateProfileInputModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        public string? MobileNumber { get; set; }

        public int? PreferredUniversityId { get; set; }

        public IFormFile? PhotoFile { get; set; }

        public bool RemovePhoto { get; set; }
    }

    public class ChangePasswordInputModel
    {
        [Required(ErrorMessage = "Enter your current password.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a new password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm your new password.")]
        public string ConfirmNewPassword { get; set; } = string.Empty;

        [StringLength(6)]
        public string VerificationCode { get; set; } = string.Empty;
    }

    public class SettingsViewModel
    {
        public int UserId { get; set; }
        public string Initials { get; set; } = string.Empty;
        public string? ProfilePhotoUrl { get; set; }
        public string Role { get; set; } = "Student";

        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string MobileNumber { get; set; } = string.Empty;
        public int? PreferredUniversityId { get; set; }
        public List<University> Universities { get; set; } = new();

        public bool IsIdVerified { get; set; }
        public string VerificationStatus { get; set; } = "None";
        public string VerifiedIdType { get; set; } = "Valid ID";
        public string ApprovedDateLabel { get; set; } = string.Empty;
        public string? RejectionReason { get; set; }

        public bool NotifyNewMessages { get; set; } = true;
        public bool NotifyRentalUpdates { get; set; } = true;
        public bool NotifyTips { get; set; } = false;
    }
}