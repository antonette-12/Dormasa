namespace Dormasa.Web.Services
{
    public interface IEmailVerificationService
    {
        Task<(bool Success, string Message, int CooldownSeconds)> SendVerificationCodeAsync(
            string email,
            string purpose);

        Task<(bool Success, string? ErrorMessage)> VerifyCodeAsync(
            string email,
            string code,
            string purpose,
            bool consumeOnMatch = true);
    }
}
