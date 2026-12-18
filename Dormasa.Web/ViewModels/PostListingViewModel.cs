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
        public string DormType { get; set; } = "Co-ed";

        [Required]
        public string RoomType { get; set; } = "Shared";

        [Range(1, 20)]
        public int? BedsPerRoom { get; set; }

        public int UniversityId { get; set; }

        [Range(0, 50000)]
        public int DistanceMeters { get; set; }

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        [StringLength(200)]
        public string? Address { get; set; }

        [Range(0, 100000)]
        public decimal? MonthlyRent { get; set; }

        [StringLength(60)]
        public string DepositTerms { get; set; } = string.Empty;

        [StringLength(60)]
        public string AdvancePaymentTerms { get; set; } = string.Empty;

        [Range(1, 500)]
        public int? TotalSlots { get; set; }

        [Range(0, 500)]
        public int? AvailableSlots { get; set; }

        public List<IFormFile> UploadedPhotos { get; set; } = new();
        public List<string> ExistingPhotoUrls { get; set; } = new();
        public int ExistingPlaceholderPhotos { get; set; }

        public List<string> Amenities { get; set; } = new();

        [StringLength(1000)]
        public string? Description { get; set; }

        public string SubmitAction { get; set; } = "publish";

        public bool IsLandlordVerified { get; set; } = true;

        public List<University> Universities { get; set; } = new();
    }
}