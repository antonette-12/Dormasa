using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class UserNotification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public AppUser? User { get; set; }

        [Required]
        [StringLength(30)]
        public string Category { get; set; } = "System";

        [Required]
        [StringLength(30)]
        public string IconType { get; set; } = "message";

        [Required]
        [StringLength(30)]
        public string TimeGroup { get; set; } = "Today";

        [Required]
        [StringLength(160)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(400)]
        public string Body { get; set; } = string.Empty;

        [Required]
        [StringLength(40)]
        public string TimeLabel { get; set; } = string.Empty;

        [StringLength(40)]
        public string? ActionLabel { get; set; }

        [StringLength(260)]
        public string? ActionUrl { get; set; }

        public bool IsRead { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}