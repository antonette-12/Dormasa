using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class Conversation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int StudentId { get; set; }

        [ForeignKey(nameof(StudentId))]
        public AppUser? Student { get; set; }

        [Required]
        public int LandlordId { get; set; }

        [ForeignKey(nameof(LandlordId))]
        public AppUser? Landlord { get; set; }

        [Required]
        public int AccommodationId { get; set; }

        [ForeignKey(nameof(AccommodationId))]
        public Accommodation? Accommodation { get; set; }

        public DateTime LastMessageAt { get; set; } = DateTime.UtcNow;

        public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    }
}