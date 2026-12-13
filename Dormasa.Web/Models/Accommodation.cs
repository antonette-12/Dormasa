using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class Accommodation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UniversityId { get; set; }

        [ForeignKey(nameof(UniversityId))]
        public University? University { get; set; }

        [Required]
        public int LandlordId { get; set; }

        [ForeignKey(nameof(LandlordId))]
        public AppUser? Landlord { get; set; }

        [Required]
        [StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string AccommodationType { get; set; } = "Dorm"; // Dorm, Apartment, Bedspace

        [Required]
        [StringLength(20)]
        public string DormType { get; set; } = "Co-ed"; // Male-only, Female-only, Co-ed

        [Required]
        [StringLength(20)]
        public string RoomType { get; set; } = "Shared"; // Private, Shared

        [Required]
        [Range(500, 100000)]
        public decimal MonthlyRent { get; set; }

        [Range(0, 50000)]
        public int DistanceMeters { get; set; }

        [Required]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(300)]
        public string? ImageUrl { get; set; }

        [Range(0, 5)]
        public decimal AverageRating { get; set; }

        [Range(0, 100000)]
        public int ReviewCount { get; set; }

        public bool IsTopRated { get; set; }

        [Range(0, 500)]
        public int AvailableSlots { get; set; } = 1;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string FormattedDistance =>
            DistanceMeters >= 1000
                ? $"{(DistanceMeters / 1000.0):0.#} km"
                : $"{DistanceMeters} m";
    }
}