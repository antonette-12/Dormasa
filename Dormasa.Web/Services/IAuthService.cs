using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface IAuthService
    {
        string HashPassword(string password);
        bool VerifyPassword(string password, string storedHash);
        Task<AppUser?> AuthenticateAsync(string email, string password);
        Task<(bool Success, string? ErrorMessage, AppUser? User)> RegisterAsync(RegisterViewModel model);
    }
}