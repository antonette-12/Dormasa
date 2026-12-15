using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface IAccommodationService
    {
        Task<BrowseViewModel> GetBrowseDataAsync(BrowseViewModel filter, int? currentUserId = null);
        Task<bool> ToggleSaveAsync(int userId, int accommodationId);
        Task<SavedPlacesViewModel> GetSavedPlacesAsync(int userId, string? statusFilter = "All", string? sortBy = "Recent");
        Task<ListingDetailsViewModel?> GetListingDetailsAsync(int accommodationId, int? currentUserId = null, string reviewSort = "Newest");
        Task<int?> MarkReviewHelpfulAsync(int reviewId);
        Task<(bool Success, string Message)> SubmitRentalRequestAsync(int studentId, int accommodationId);
        Task<WriteReviewViewModel?> GetWriteReviewModelAsync(int accommodationId, int userId);
        Task<(bool Success, string? ErrorMessage, TenantReview? Review)> AddReviewAsync(int userId, WriteReviewViewModel model);
        Task<CompareViewModel> GetCompareDataAsync(
            IReadOnlyList<int>? requestedIds = null,
            bool showOnlyDifferences = true,
            bool useDefaultWhenNull = true);
    }
}