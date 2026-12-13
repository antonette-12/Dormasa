using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface IAdminService
    {
        Task<AdminVerificationQueueViewModel> GetVerificationQueueAsync(
            string? status = "Pending",
            string? role = null,
            string? searchQuery = null);

        Task<int> GetPendingVerificationCountAsync();

        Task<(bool Success, string Message)> ApproveVerificationAsync(int verificationId);

        Task<(bool Success, string Message)> RejectVerificationAsync(int verificationId, string? reason = null);
    }
}