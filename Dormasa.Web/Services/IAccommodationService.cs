using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface IAccommodationService
    {
        Task<BrowseViewModel> GetBrowseDataAsync(BrowseViewModel filter, int? currentUserId = null);
        Task<bool> ToggleSaveAsync(int userId, int accommodationId);
    }
}