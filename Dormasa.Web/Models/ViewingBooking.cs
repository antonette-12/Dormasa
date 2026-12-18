using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class ViewingBooking
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int AccommodationId { get; set; }

        [ForeignKey(nameof(AccommodationId))]
        public Accommodation? Accommodation { get; set; }

        [Required]
        public int StudentId { get; set; }

        [ForeignKey(nameof(StudentId))]
        public AppUser? Student { get; set; }

        [Required]
        public int LandlordId { get; set; }

        [ForeignKey(nameof(LandlordId))]
        public AppUser? Landlord { get; set; }

        [Required]
        public DateTime ViewingDate { get; set; }

        [Required]
        [StringLength(20)]
        public string TimeSlot { get; set; } = string.Empty;

        [Range(1, 3)]
        public int VisitorCount { get; set; } = 1;

        [StringLength(400)]
        public string? StudentNote { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}