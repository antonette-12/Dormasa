using System.ComponentModel.DataAnnotations;
using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class WriteReviewViewModel
    {
        public int AccommodationId { get; set; }

        [Range(1, 5, ErrorMessage = "Please select a star rating from 1 to 5.")]
        public int Rating { get; set; } = 4;

        public List<string> Highlights { get; set; } = new();

        [Required(ErrorMessage = "Please write at least 20 characters so your review helps others.")]
        [StringLength(500, MinimumLength = 20, ErrorMessage = "Please write at least 20 characters so your review helps others.")]
        public string Comment { get; set; } = string.Empty;

        public Accommodation? Listing { get; set; }
        public bool IsReviewerVerified { get; set; } = true;
        public string PublicReviewerName { get; set; } = string.Empty;
        public string StayPeriodRange { get; set; } = "Aug 2025 to Jun 2026";
    }
}