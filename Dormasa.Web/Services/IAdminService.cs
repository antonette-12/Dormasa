using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface IAdminService
    {
        Task<AdminVerificationQueueViewModel> GetVerificationQueueAsync(
            string? status = "Pending",
            string? role = null,
            string? searchQuery = null);

        Task<AdminReviewVerificationViewModel?> GetVerificationDetailAsync(int verificationId);

        Task<int> GetPendingVerificationCountAsync();

        Task<(bool Success, string Message)> ApproveVerificationAsync(
            int verificationId,
            bool allChecksConfirmed = true);

        Task<(bool Success, string Message)> RejectVerificationAsync(
            int verificationId,
            string? reason = null,
            string? note = null);
    }
}