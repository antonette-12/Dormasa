using Dormasa.Web.Models;

namespace Dormasa.Web.Services
{
    public interface IAuthService
    {
        string HashPassword(string password);
        bool VerifyPassword(string password, string storedHash);
        Task<AppUser?> AuthenticateAsync(string email, string password);
    }
}