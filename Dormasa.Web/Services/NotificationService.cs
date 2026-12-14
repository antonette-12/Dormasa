using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Web.Services
{
    public class NotificationService : INotificationService
    {
        private static readonly string[] GroupDisplayOrder = { "Today", "This week", "Earlier" };

        private static readonly HashSet<string> AllowedFilters = new(StringComparer.OrdinalIgnoreCase)
        {
            "All",
            "Unread",
            "Messages",
            "Requests",
            "Reviews"
        };

        private readonly ApplicationDbContext _db;

        public NotificationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<NotificationBellViewModel> GetBellSummaryAsync(int userId, int maxItems = 3)
        {
            int unreadCount = await _db.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            List<UserNotification> recent = await _db.Notifications
                .Where(n => n.UserId == userId)
                .OrderBy(n => n.IsRead)
                .ThenByDescending(n => n.CreatedAt)
                .Take(Math.Max(1, maxItems))
                .ToListAsync();

            return new NotificationBellViewModel
            {
                UnreadCount = unreadCount,
                RecentItems = recent
            };
        }

        public async Task<NotificationsPageViewModel> GetNotificationsPageAsync(int userId, string? filter = "All")
        {
            string normalizedFilter = NormalizeFilter(filter);

            int unreadCount = await _db.Notifications
                .CountAsync(n => n.UserId == userId && !n.IsRead);

            IQueryable<UserNotification> query = _db.Notifications
                .Where(n => n.UserId == userId);

            if (normalizedFilter == "Unread")
            {
                query = query.Where(n => !n.IsRead);
            }
            else if (normalizedFilter != "All")
            {
                query = query.Where(n => n.Category == normalizedFilter);
            }

            List<UserNotification> matched = await query
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            var groups = new List<NotificationGroupViewModel>();
            foreach (string groupName in GroupDisplayOrder)
            {
                List<UserNotification> bucketItems = matched
                    .Where(n => string.Equals(n.TimeGroup, groupName, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (bucketItems.Count > 0)
                {
                    groups.Add(new NotificationGroupViewModel
                    {
                        GroupTitle = groupName,
                        Items = bucketItems
                    });
                }
            }

            List<UserNotification> uncategorized = matched
                .Where(n => !GroupDisplayOrder.Any(g => string.Equals(g, n.TimeGroup, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            if (uncategorized.Count > 0)
            {
                groups.Add(new NotificationGroupViewModel
                {
                    GroupTitle = "Recent",
                    Items = uncategorized
                });
            }

            return new NotificationsPageViewModel
            {
                UnreadCount = unreadCount,
                SelectedFilter = normalizedFilter,
                Groups = groups
            };
        }

        public async Task<string?> MarkAsReadAndGetUrlAsync(int userId, int notificationId)
        {
            UserNotification? notification = await _db.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId);

            if (notification == null)
            {
                return null;
            }

            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _db.SaveChangesAsync();
            }

            return string.IsNullOrWhiteSpace(notification.ActionUrl)
                ? "/Notifications"
                : notification.ActionUrl;
        }

        public async Task<int> MarkAllAsReadAsync(int userId)
        {
            List<UserNotification> unreadItems = await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            if (unreadItems.Count == 0)
            {
                return 0;
            }

            foreach (UserNotification item in unreadItems)
            {
                item.IsRead = true;
            }

            await _db.SaveChangesAsync();
            return unreadItems.Count;
        }

        private static string NormalizeFilter(string? filter)
        {
            if (string.IsNullOrWhiteSpace(filter))
            {
                return "All";
            }

            foreach (string allowed in AllowedFilters)
            {
                if (string.Equals(allowed, filter.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return allowed;
                }
            }

            return "All";
        }
    }
}