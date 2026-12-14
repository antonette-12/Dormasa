using System.ComponentModel.DataAnnotations;
using Dormasa.Web.Models;
using Microsoft.AspNetCore.Http;

namespace Dormasa.Web.ViewModels
{
    public class PostListingViewModel
    {
        public int? Id { get; set; }

        [StringLength(120)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string AccommodationType { get; set; } = "Bedspace";

        [Required]
        public string DormType { get; set; } = "Female-only";

        [Required]
        public string RoomType { get; set; } = "Shared";

        [Range(1, 20)]
        public int? BedsPerRoom { get; set; } = 4;

        public int UniversityId { get; set; }

        [Range(0, 50000)]
        public int DistanceMeters { get; set; } = 250;

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        [Range(0, 100000)]
        public decimal MonthlyRent { get; set; } = 4500m;

        [StringLength(60)]
        public string DepositTerms { get; set; } = "1 month";

        [StringLength(60)]
        public string AdvancePaymentTerms { get; set; } = "1 month";

        [Range(1, 500)]
        public int TotalSlots { get; set; } = 12;

        [Range(0, 500)]
        public int AvailableSlots { get; set; } = 3;

        public List<IFormFile> UploadedPhotos { get; set; } = new();
        public List<string> ExistingPhotoUrls { get; set; } = new();
        public int ExistingPlaceholderPhotos { get; set; }

        public List<string> Amenities { get; set; } = new()
        {
            "Free Wi-Fi",
            "Laundry area",
            "Study area",
            "CCTV and guard",
            "Water included"
        };

        [StringLength(1000)]
        public string? Description { get; set; }

        public string SubmitAction { get; set; } = "publish";

        public List<University> Universities { get; set; } = new();
    }
}