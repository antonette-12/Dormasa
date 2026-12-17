using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class AppUser
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [StringLength(20)]
        public string? MobileNumber { get; set; }

        [StringLength(300)]
        public string? ProfilePhotoUrl { get; set; }

        public int? PreferredUniversityId { get; set; }

        [ForeignKey(nameof(PreferredUniversityId))]
        public University? PreferredUniversity { get; set; }

        [Required]
        [StringLength(256)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "Student";

        public bool IsIdVerified { get; set; }

        public bool NotifyNewMessages { get; set; } = true;

        public bool NotifyRentalUpdates { get; set; } = true;

        public bool NotifyTips { get; set; } = false;

        [Required]
        [StringLength(20)]
        public string AccountStatus { get; set; } = "Active";

        public int ReportsAgainstCount { get; set; }

        [StringLength(200)]
        public string? SuspensionReason { get; set; }

        [StringLength(400)]
        public string? AdminInternalNote { get; set; }

        public DateTime? SuspendedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}