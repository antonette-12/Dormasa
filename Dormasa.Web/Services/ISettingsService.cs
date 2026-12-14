using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface ISettingsService
    {
        Task<SettingsViewModel?> GetSettingsAsync(int userId);

        Task<(bool Success, string Message, AppUser? UpdatedUser)> UpdateProfileAsync(
            int userId,
            UpdateProfileInputModel input,
            string webRootPath);

        Task<(bool Success, string Message)> UpdatePasswordAsync(
            int userId,
            ChangePasswordInputModel input);

        Task<bool> UpdateNotificationsAsync(
            int userId,
            bool notifyNewMessages,
            bool notifyRentalUpdates,
            bool notifyTips);

        Task<(bool Success, string Message)> DeleteAccountAsync(int userId);
    }
}