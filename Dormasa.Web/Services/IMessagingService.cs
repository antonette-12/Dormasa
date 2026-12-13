using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface IMessagingService
    {
        Task<MessagesViewModel> GetInboxAsync(
            int userId,
            int? activeConversationId = null,
            string? searchTerm = null,
            bool unreadOnly = false,
            bool markActiveRead = false);

        Task<ChatMessage?> SendMessageAsync(
            int senderId,
            int conversationId,
            string content,
            string? attachmentUrl = null);

        Task<int?> GetOrCreateConversationAsync(int studentId, int accommodationId);
    }
}