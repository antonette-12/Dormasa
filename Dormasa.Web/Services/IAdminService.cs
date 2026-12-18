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

        Task<AdminListingsViewModel> GetAdminListingsAsync(
            string? status = "All",
            int? universityId = null,
            string? accommodationType = null,
            string? searchQuery = null,
            int page = 1,
            int pageSize = 6);

        Task<ListingDetailsViewModel?> GetListingPreviewAsync(int accommodationId);

        Task<(bool Success, string Message)> TogglePauseListingAsync(int accommodationId);

        Task<(bool Success, string Message)> ResolveListingReportAsync(int accommodationId, string decision);

        Task<(bool Success, string Message)> FlagListingReportedAsync(int accommodationId, string? reason = null);

        Task<(bool Success, string Message)> DeleteListingAsAdminAsync(int accommodationId);

        Task<AdminReviewsViewModel> GetAdminReviewsAsync(
            string? status = "All",
            int? rating = null,
            string? searchQuery = null,
            int page = 1,
            int pageSize = 6);

        Task<(bool Success, string Message)> KeepReviewAsync(int reviewId);

        Task<(bool Success, string Message)> RemoveReviewAsync(int reviewId, string? reason, string? note = null);

        Task<(bool Success, string Message)> RestoreReviewAsync(int reviewId);

        Task<(bool Success, string Message)> FlagReviewReportedAsync(int reviewId, string? summary = null);

        Task<AdminUsersViewModel> GetAdminUsersAsync(
            string? tab = "All",
            string? verification = null,
            string? searchQuery = null,
            int page = 1,
            int pageSize = 6);

        Task<(bool Success, string Message)> SuspendUserAsync(
            int userId,
            string? reason,
            string? internalNote = null);

        Task<(bool Success, string Message)> RestoreUserAsync(int userId);
    }
}