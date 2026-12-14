using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface INotificationService
    {
        Task<NotificationBellViewModel> GetBellSummaryAsync(int userId, int maxItems = 3);
        Task<NotificationsPageViewModel> GetNotificationsPageAsync(int userId, string? filter = "All");
        Task<string?> MarkAsReadAndGetUrlAsync(int userId, int notificationId);
        Task<int> MarkAllAsReadAsync(int userId);
    }
}