using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dormasa.Web.Services
{
    public class MessagingService : IMessagingService
    {
        private readonly ApplicationDbContext _db;

        public MessagingService(ApplicationDbContext db)
        {
            _db = db;
        }

        public static string ComputeInitials(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
            {
                return "U";
            }

            string[] parts = fullName.Split(new[] { ' ', '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
            }

            return char.ToUpperInvariant(parts[0][0]).ToString();
        }

        public async Task<MessagesViewModel> GetInboxAsync(
            int userId,
            int? activeConversationId = null,
            string? searchTerm = null,
            bool unreadOnly = false,
            bool markActiveRead = false)
        {
            if (markActiveRead && activeConversationId.HasValue)
            {
                List<ChatMessage> unreadInThread = await _db.ChatMessages
                    .Where(m => m.ConversationId == activeConversationId.Value && m.SenderId != userId && !m.IsRead)
                    .ToListAsync();

                if (unreadInThread.Count > 0)
                {
                    foreach (ChatMessage msg in unreadInThread)
                    {
                        msg.IsRead = true;
                    }
                    await _db.SaveChangesAsync();
                }
            }

            List<Conversation> allConversations = await _db.Conversations
                .Include(c => c.Student)
                .Include(c => c.Landlord)
                .Include(c => c.Accommodation)
                .Include(c => c.Messages)
                .Where(c => c.StudentId == userId || c.LandlordId == userId)
                .OrderByDescending(c => c.LastMessageAt)
                .ToListAsync();

            var allSummaries = new List<ConversationSummaryItem>();

            foreach (Conversation conv in allConversations)
            {
                bool userIsStudent = conv.StudentId == userId;
                AppUser? partner = userIsStudent ? conv.Landlord : conv.Student;
                string partnerName = partner?.FullName ?? "Dormasa User";
                bool partnerVerified = partner?.IsIdVerified ?? false;
                string roleLabel = userIsStudent ? "Verified landlord" : "Verified student";

                ChatMessage? lastMsg = conv.Messages
                    .OrderByDescending(m => m.SentAt)
                    .ThenByDescending(m => m.Id)
                    .FirstOrDefault();

                int unreadCount = conv.Messages.Count(m => m.SenderId != userId && !m.IsRead);

                allSummaries.Add(new ConversationSummaryItem
                {
                    ConversationId = conv.Id,
                    PartnerName = partnerName,
                    PartnerInitials = ComputeInitials(partnerName),
                    PartnerIsVerified = partnerVerified,
                    PartnerRoleLabel = roleLabel,
                    AccommodationTitle = conv.Accommodation?.Title ?? "Direct inquiry",
                    LastMessagePreview = lastMsg?.Content ?? "Start the conversation",
                    LastMessageTimeLabel = FormatTimeLabel(lastMsg),
                    UnreadCount = unreadCount
                });
            }

            int totalUnreadThreads = allSummaries.Count(s => s.UnreadCount > 0);

            IEnumerable<ConversationSummaryItem> filtered = allSummaries;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim().ToLower();
                filtered = filtered.Where(s =>
                    s.PartnerName.ToLower().Contains(term) ||
                    s.AccommodationTitle.ToLower().Contains(term) ||
                    s.LastMessagePreview.ToLower().Contains(term));
            }

            if (unreadOnly)
            {
                filtered = filtered.Where(s => s.UnreadCount > 0);
            }

            List<ConversationSummaryItem> visibleThreads = filtered.ToList();

            int? targetId = activeConversationId;
            if (!targetId.HasValue || !visibleThreads.Any(t => t.ConversationId == targetId.Value))
            {
                targetId = visibleThreads.FirstOrDefault()?.ConversationId;
            }

            Conversation? activeConv = targetId.HasValue
                ? allConversations.FirstOrDefault(c => c.Id == targetId.Value)
                : null;

            var vm = new MessagesViewModel
            {
                CurrentUserId = userId,
                SearchTerm = searchTerm,
                UnreadOnly = unreadOnly,
                UnreadThreadCount = totalUnreadThreads,
                Threads = visibleThreads,
                ActiveConversation = activeConv
            };

            if (activeConv != null)
            {
                ConversationSummaryItem? activeSummary = allSummaries
                    .FirstOrDefault(s => s.ConversationId == activeConv.Id);

                vm.ActivePartnerName = activeSummary?.PartnerName ?? "User";
                vm.ActivePartnerInitials = activeSummary?.PartnerInitials ?? "U";
                vm.ActivePartnerRoleLabel = activeSummary?.PartnerRoleLabel ?? "Verified landlord";
                vm.ActivePartnerIsVerified = activeSummary?.PartnerIsVerified ?? false;
                vm.ActiveMessages = activeConv.Messages
                    .OrderBy(m => m.SentAt)
                    .ThenBy(m => m.Id)
                    .ToList();
            }

            return vm;
        }

        public async Task<ChatMessage?> SendMessageAsync(
            int senderId,
            int conversationId,
            string content,
            string? attachmentUrl = null)
        {
            if (string.IsNullOrWhiteSpace(content) && string.IsNullOrWhiteSpace(attachmentUrl))
            {
                return null;
            }

            Conversation? conv = await _db.Conversations
                .Include(c => c.Student)
                .Include(c => c.Landlord)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

            if (conv == null || (conv.StudentId != senderId && conv.LandlordId != senderId))
            {
                return null;
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                List<ChatMessage> unreadIncoming = await _db.ChatMessages
                    .Where(m => m.ConversationId == conversationId && m.SenderId != senderId && !m.IsRead)
                    .ToListAsync();

                foreach (ChatMessage msg in unreadIncoming)
                {
                    msg.IsRead = true;
                }

                DateTime nowUtc = DateTime.UtcNow;
                string timeLabel = DateTime.Now.ToString("h:mm tt");
                string cleanContent = string.IsNullOrWhiteSpace(content) ? "Sent an image" : content.Trim();

                var newMessage = new ChatMessage
                {
                    ConversationId = conversationId,
                    SenderId = senderId,
                    Content = cleanContent,
                    AttachmentUrl = attachmentUrl,
                    DisplayTimeLabel = timeLabel,
                    IsRead = false,
                    SentAt = nowUtc
                };

                _db.ChatMessages.Add(newMessage);
                conv.LastMessageAt = nowUtc;

                AppUser? sender = conv.StudentId == senderId ? conv.Student : conv.Landlord;
                AppUser? recipient = conv.StudentId == senderId ? conv.Landlord : conv.Student;

                if (recipient != null && recipient.NotifyNewMessages)
                {
                    string senderDisplay = sender?.FullName ?? "A user";
                    string previewBody = cleanContent.Length > 90
                        ? cleanContent[..90] + "..."
                        : cleanContent;

                    _db.Notifications.Add(new UserNotification
                    {
                        UserId = recipient.Id,
                        Category = "Messages",
                        IconType = "message",
                        TimeGroup = "Today",
                        Title = $"{senderDisplay} sent you a message",
                        Body = previewBody,
                        TimeLabel = timeLabel,
                        ActionLabel = "Reply",
                        ActionUrl = $"/Messages?id={conversationId}",
                        IsRead = false,
                        CreatedAt = nowUtc
                    });
                }

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                return newMessage;
            }
            catch
            {
                if (tx != null)
                {
                    await tx.RollbackAsync();
                }
                throw;
            }
            finally
            {
                if (tx != null)
                {
                    await tx.DisposeAsync();
                }
            }
        }

        public async Task<int?> GetOrCreateConversationAsync(int studentId, int accommodationId)
        {
            Accommodation? listing = await _db.Accommodations
                .FirstOrDefaultAsync(a => a.Id == accommodationId && a.ListingStatus != "Draft");

            if (listing == null)
            {
                return null;
            }

            Conversation? existing = await _db.Conversations.FirstOrDefaultAsync(c =>
                c.AccommodationId == accommodationId &&
                ((c.StudentId == studentId && c.LandlordId == listing.LandlordId) ||
                 (c.LandlordId == studentId)));

            if (existing != null)
            {
                return existing.Id;
            }

            if (studentId == listing.LandlordId)
            {
                return null;
            }

            Conversation? existingDirect = await _db.Conversations.FirstOrDefaultAsync(c =>
                c.AccommodationId == null &&
                c.StudentId == studentId &&
                c.LandlordId == listing.LandlordId);

            if (existingDirect != null)
            {
                existingDirect.AccommodationId = accommodationId;
                await _db.SaveChangesAsync();
                return existingDirect.Id;
            }

            var conversation = new Conversation
            {
                StudentId = studentId,
                LandlordId = listing.LandlordId,
                AccommodationId = accommodationId,
                LastMessageAt = DateTime.UtcNow
            };

            _db.Conversations.Add(conversation);
            await _db.SaveChangesAsync();
            return conversation.Id;
        }

        private static string FormatTimeLabel(ChatMessage? message)
        {
            if (message == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(message.DisplayTimeLabel))
            {
                return message.DisplayTimeLabel;
            }

            return message.SentAt.ToLocalTime().ToString("h:mm tt");
        }
    }
}