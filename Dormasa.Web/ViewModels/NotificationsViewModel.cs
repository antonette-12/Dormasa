using Dormasa.Web.Models;

namespace Dormasa.Web.ViewModels
{
    public class NotificationGroupViewModel
    {
        public string GroupTitle { get; set; } = string.Empty;
        public List<UserNotification> Items { get; set; } = new();
    }

    public class NotificationBellViewModel
    {
        public int UnreadCount { get; set; }
        public List<UserNotification> RecentItems { get; set; } = new();
    }

    public class NotificationsPageViewModel
    {
        public int UnreadCount { get; set; }
        public string SelectedFilter { get; set; } = "All";
        public List<NotificationGroupViewModel> Groups { get; set; } = new();
    }
}