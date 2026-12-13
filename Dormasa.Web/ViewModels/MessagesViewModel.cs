using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class ConversationSummaryItem
    {
        public int ConversationId { get; set; }
        public string PartnerName { get; set; } = string.Empty;
        public string PartnerInitials { get; set; } = string.Empty;
        public bool PartnerIsVerified { get; set; }
        public string PartnerRoleLabel { get; set; } = "Verified landlord";
        public string AccommodationTitle { get; set; } = string.Empty;
        public string LastMessagePreview { get; set; } = string.Empty;
        public string LastMessageTimeLabel { get; set; } = string.Empty;
        public int UnreadCount { get; set; }
    }

    public class MessagesViewModel
    {
        public int CurrentUserId { get; set; }
        public string? SearchTerm { get; set; }
        public bool UnreadOnly { get; set; }
        public int UnreadThreadCount { get; set; }

        public List<ConversationSummaryItem> Threads { get; set; } = new();
        public Conversation? ActiveConversation { get; set; }
        public string ActivePartnerName { get; set; } = string.Empty;
        public string ActivePartnerInitials { get; set; } = string.Empty;
        public string ActivePartnerRoleLabel { get; set; } = "Verified landlord";
        public bool ActivePartnerIsVerified { get; set; }
        public List<ChatMessage> ActiveMessages { get; set; } = new();
    }
}