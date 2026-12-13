using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class IdVerification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public AppUser? User { get; set; }

        [Required]
        [StringLength(60)]
        public string IdType { get; set; } = string.Empty;

        [Required]
        [StringLength(260)]
        public string FrontFilePath { get; set; } = string.Empty;

        [Required]
        [StringLength(260)]
        public string BackFilePath { get; set; } = string.Empty;

        [Required]
        [StringLength(260)]
        public string SelfieFilePath { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        public bool IsResubmitted { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedAt { get; set; }

        [StringLength(300)]
        public string? RejectionReason { get; set; }
    }
}