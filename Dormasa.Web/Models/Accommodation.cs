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
        public string AccommodationType { get; set; } = "Bedspace";

        [Required]
        [StringLength(20)]
        public string DormType { get; set; } = "Co-ed";

        [Required]
        [StringLength(20)]
        public string RoomType { get; set; } = "Shared";

        [Range(1, 20)]
        public int BedsPerRoom { get; set; } = 4;

        [Required]
        [Range(500, 100000)]
        public decimal MonthlyRent { get; set; }

        [Range(0, 50000)]
        public int DistanceMeters { get; set; }

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        [Required]
        [StringLength(200)]
        public string Address { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(300)]
        public string? ImageUrl { get; set; }

        [StringLength(1500)]
        public string? PhotoUrlsCsv { get; set; }

        [Range(0, 5)]
        public decimal AverageRating { get; set; }

        [Range(0, 100000)]
        public int ReviewCount { get; set; }

        public bool IsTopRated { get; set; }

        [Range(0, 500)]
        public int AvailableSlots { get; set; } = 3;

        [Range(1, 500)]
        public int TotalSlots { get; set; } = 12;

        [Required]
        [StringLength(60)]
        public string RoomCapacityLabel { get; set; } = "Shared, 4 per room";

        [Required]
        [StringLength(60)]
        public string DepositTerms { get; set; } = "1 month";

        [Required]
        [StringLength(60)]
        public string AdvancePaymentTerms { get; set; } = "1 month";

        [Required]
        [StringLength(400)]
        public string AmenitiesCsv { get; set; } = "Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included";

        [Range(0, 30)]
        public int PhotoCount { get; set; } = 6;

        [Required]
        [StringLength(20)]
        public string ListingStatus { get; set; } = "Active";

        public bool IsActive { get; set; } = true;

        public bool IsReported { get; set; }

        [StringLength(300)]
        public string? ReportReason { get; set; }

        [StringLength(100)]
        public string? ReportedByName { get; set; }

        public DateTime? ReportedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<TenantReview> Reviews { get; set; } = new List<TenantReview>();

        public string FormattedDistance =>
            DistanceMeters >= 1000
                ? $"{(DistanceMeters / 1000.0):0.##} km"
                : $"{DistanceMeters} m";

        public int EstimatedWalkMinutes =>
            Math.Max(1, (int)Math.Round(DistanceMeters / 80.0));
    }
}