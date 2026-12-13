using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Http;

namespace Dormasa.Web.Services
{
    public interface IVerificationService
    {
        string? ValidateFile(IFormFile? file, string fieldLabel);
        Task<(bool Success, string? ErrorMessage, IdVerification? Verification)> SubmitVerificationAsync(
            int userId,
            VerifyIdentityViewModel model,
            string storageRootPath);
    }
}