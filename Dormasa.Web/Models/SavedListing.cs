using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class SavedListing
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public AppUser? User { get; set; }

        [Required]
        public int AccommodationId { get; set; }

        [ForeignKey(nameof(AccommodationId))]
        public Accommodation? Accommodation { get; set; }

        public DateTime SavedAt { get; set; } = DateTime.UtcNow;
    }
}