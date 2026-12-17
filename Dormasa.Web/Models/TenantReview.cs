using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class TenantReview
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int AccommodationId { get; set; }

        [ForeignKey(nameof(AccommodationId))]
        public Accommodation? Accommodation { get; set; }

        [Required]
        [StringLength(80)]
        public string ReviewerName { get; set; } = string.Empty;

        [Required]
        [StringLength(60)]
        public string StayPeriod { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string ReviewMonthLabel { get; set; } = string.Empty;

        [Range(1, 5)]
        public int Rating { get; set; } = 5;

        [StringLength(200)]
        public string? HighlightsCsv { get; set; }

        [Required]
        [StringLength(1000)]
        public string Comment { get; set; } = string.Empty;

        [StringLength(600)]
        public string? LandlordReply { get; set; }

        [Range(0, 10000)]
        public int HelpfulCount { get; set; }

        [Required]
        [StringLength(20)]
        public string ModerationStatus { get; set; } = "Published";

        [StringLength(300)]
        public string? ReportSummary { get; set; }

        [StringLength(200)]
        public string? RemovalReason { get; set; }

        [StringLength(400)]
        public string? RemovalNote { get; set; }

        public DateTime? RemovedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}