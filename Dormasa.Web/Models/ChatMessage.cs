using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dormasa.Web.Models
{
    public class ChatMessage
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ConversationId { get; set; }

        [ForeignKey(nameof(ConversationId))]
        public Conversation? Conversation { get; set; }

        [Required]
        public int SenderId { get; set; }

        [ForeignKey(nameof(SenderId))]
        public AppUser? Sender { get; set; }

        [Required]
        [StringLength(1000)]
        public string Content { get; set; } = string.Empty;

        [StringLength(300)]
        public string? AttachmentUrl { get; set; }

        [StringLength(30)]
        public string? DisplayTimeLabel { get; set; }

        public bool IsRead { get; set; }

        public DateTime SentAt { get; set; } = DateTime.UtcNow;
    }
}