using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface ILandlordService
    {
        Task<LandlordDashboardViewModel> GetDashboardAsync(int landlordId);
        Task<(bool Success, string Message)> ApproveRequestAsync(int landlordId, int requestId);
        Task<(bool Success, string Message)> DeclineRequestAsync(int landlordId, int requestId);
        Task<int?> OpenConversationForRequestAsync(int landlordId, int requestId);
        Task<bool> ToggleDraftStatusAsync(int landlordId, int accommodationId);
        Task<bool> DeleteListingAsync(int landlordId, int accommodationId);
        Task<int> GetUnreadMessageCountAsync(int userId);
        Task<PostListingViewModel?> GetPostListingModelAsync(int landlordId, int? listingId = null);
        Task<(bool Success, string? ErrorMessage, Accommodation? Listing)> SaveListingAsync(
            int landlordId,
            PostListingViewModel model,
            string webRootPath);
    }
}