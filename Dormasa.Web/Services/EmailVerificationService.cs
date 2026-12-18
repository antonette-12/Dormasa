using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Dormasa.Web.Services
{
    public class EmailVerificationService : IEmailVerificationService
    {
        public const int CodeExpiryMinutes = 10;
        public const int ResendCooldownSeconds = 60;

        private static readonly HashSet<string> SeededDemoAccountEmails = new(StringComparer.OrdinalIgnoreCase)
        {
            "admin@dormasa.ph",
            "magtanggol.gatdula@gmail.com",
            "dominador.dimagiba@gmail.com",
            "lucio.margallo@gmail.com",
            "nashty.ann@gmail.com",
            "jhunalyn.batumbakal@gmail.com",
            "kyuzhel.manginday@gmail.com",
            "malou.wang@gmail.com",
            "keanu.reeves@gmail.com",
            "haytham.ezio@gmail.com",
            "frettymae.domingo@gmail.com"
        };

        private readonly ApplicationDbContext _db;
        private readonly IConfiguration? _configuration;
        private readonly ILogger<EmailVerificationService>? _logger;

        public EmailVerificationService(
            ApplicationDbContext db,
            IConfiguration? configuration = null,
            ILogger<EmailVerificationService>? logger = null)
        {
            _db = db;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<(bool Success, string Message, int CooldownSeconds)> SendVerificationCodeAsync(
            string email,
            string purpose)
        {
            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            {
                return (false, "Enter a valid email address first.", 0);
            }

            string normalizedEmail = email.Trim().ToLowerInvariant();
            string normalizedPurpose = NormalizePurpose(purpose);

            if (normalizedPurpose == "Login" || normalizedPurpose == "ChangePassword")
            {
                AppUser? existingUser = await _db.Users
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

                if (existingUser == null)
                {
                    return (false, "No account found with that email address.", 0);
                }

                if (existingUser.AccountStatus != "Active")
                {
                    return (false, "This account is currently suspended.", 0);
                }
            }
            else if (normalizedPurpose == "Register")
            {
                bool alreadyExists = await _db.Users
                    .AnyAsync(u => u.Email.ToLower() == normalizedEmail);

                if (alreadyExists)
                {
                    return (false, "An account with this email already exists.", 0);
                }
            }

            DateTime nowUtc = DateTime.UtcNow;

            EmailVerificationCode? latestCode = await _db.EmailVerificationCodes
                .Where(c => c.Email == normalizedEmail && c.Purpose == normalizedPurpose && !c.IsUsed)
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            if (latestCode != null)
            {
                double elapsedSeconds = (nowUtc - latestCode.CreatedAt).TotalSeconds;
                if (elapsedSeconds < ResendCooldownSeconds)
                {
                    int remaining = Math.Max(1, (int)Math.Ceiling(ResendCooldownSeconds - elapsedSeconds));
                    return (false, $"Please wait {remaining} seconds before requesting a new code.", remaining);
                }
            }

            List<EmailVerificationCode> previousUnused = await _db.EmailVerificationCodes
                .Where(c => c.Email == normalizedEmail && c.Purpose == normalizedPurpose && !c.IsUsed)
                .ToListAsync();

            foreach (EmailVerificationCode old in previousUnused)
            {
                old.IsUsed = true;
            }

            string sixDigitCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

            var record = new EmailVerificationCode
            {
                Email = normalizedEmail,
                Code = sixDigitCode,
                Purpose = normalizedPurpose,
                IsUsed = false,
                CreatedAt = nowUtc,
                ExpiresAt = nowUtc.AddMinutes(CodeExpiryMinutes)
            };

            _db.EmailVerificationCodes.Add(record);
            await _db.SaveChangesAsync();

            var (delivered, deliveryError) = await DeliverEmailAsync(normalizedEmail, sixDigitCode, normalizedPurpose);
            if (!delivered)
            {
                _db.EmailVerificationCodes.Remove(record);
                await _db.SaveChangesAsync();
                return (false, deliveryError ?? "Unable to send verification email right now.", 0);
            }

            return (true, "Code sent. Check your email inbox.", ResendCooldownSeconds);
        }

        public async Task<(bool Success, string? ErrorMessage)> VerifyCodeAsync(
            string email,
            string code,
            string purpose,
            bool consumeOnMatch = true)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
            {
                return (false, "Enter the 6-digit email verification code.");
            }

            string normalizedEmail = email.Trim().ToLowerInvariant();
            string trimmedCode = code.Trim();
            string normalizedPurpose = NormalizePurpose(purpose);
            DateTime nowUtc = DateTime.UtcNow;

            EmailVerificationCode? match = await _db.EmailVerificationCodes
                .Where(c =>
                    c.Email == normalizedEmail &&
                    c.Purpose == normalizedPurpose &&
                    !c.IsUsed)
                .OrderByDescending(c => c.CreatedAt)
                .FirstOrDefaultAsync();

            if (match == null || !string.Equals(match.Code, trimmedCode, StringComparison.Ordinal))
            {
                return (false, "Invalid email verification code.");
            }

            if (match.ExpiresAt < nowUtc)
            {
                return (false, "Your verification code has expired. Please request a new code.");
            }

            if (consumeOnMatch)
            {
                match.IsUsed = true;
                await _db.SaveChangesAsync();
            }

            return (true, null);
        }

        private async Task<(bool Delivered, string? ErrorMessage)> DeliverEmailAsync(string recipientEmail, string code, string purpose)
        {
            _logger?.LogWarning(
                "[Dormasa Email Verification] To: {Email} | Purpose: {Purpose} | 6-Digit Code: {Code} (Expires in {Minutes} mins)",
                recipientEmail,
                purpose,
                code,
                CodeExpiryMinutes);

            if (_configuration == null)
            {
                return (true, null);
            }

            string? smtpHost = _configuration["EmailSettings:SmtpHost"];
            string? senderEmail = _configuration["EmailSettings:SenderEmail"];
            string? senderName = _configuration["EmailSettings:SenderName"] ?? "Dormasa";
            string? appPassword = _configuration["EmailSettings:AppPassword"];
            int smtpPort = int.TryParse(_configuration["EmailSettings:SmtpPort"], out int parsedPort)
                ? parsedPort
                : 587;

            if (string.IsNullOrWhiteSpace(smtpHost) ||
                string.IsNullOrWhiteSpace(senderEmail) ||
                string.IsNullOrWhiteSpace(appPassword))
            {
                return (false, "Email sender is not configured yet. Set EmailSettings:SenderEmail and EmailSettings:AppPassword first.");
            }

            bool isRoutedDemoAccount = SeededDemoAccountEmails.Contains(recipientEmail);
            string actualSmtpRecipient = isRoutedDemoAccount ? senderEmail.Trim() : recipientEmail;

            string actionTitle = purpose switch
            {
                "Register" => "Verify your email to create your Dormasa account",
                "ChangePassword" => "Confirm your Dormasa password change",
                _ => "Your Dormasa login verification code"
            };

            if (isRoutedDemoAccount)
            {
                actionTitle = $"{actionTitle} ({recipientEmail})";
            }

            string accountNoteHtml = isRoutedDemoAccount
                ? $"<p style='background: #FDF2DA; color: #4A380B; padding: 10px 12px; border-radius: 8px; font-size: 13px;'><strong>Account:</strong> {WebUtility.HtmlEncode(recipientEmail)}</p>"
                : string.Empty;

            string htmlBody = $@"
                <div style='font-family: Segoe UI, Arial, sans-serif; max-width: 480px; margin: 0 auto; color: #121D33;'>
                    <h2 style='margin-bottom: 8px;'>Dormasa Verification Code</h2>
                    {accountNoteHtml}
                    <p style='color: #5A6270; font-size: 14px;'>Use the 6-digit verification code below to continue:</p>
                    <div style='background: #F4F5F7; border-radius: 12px; padding: 18px; text-align: center; font-size: 28px; font-weight: 800; letter-spacing: 6px; color: #121D33; margin: 18px 0;'>
                        {code}
                    </div>
                    <p style='color: #5A6270; font-size: 13px;'>This code expires in {CodeExpiryMinutes} minutes. If you did not request this code, you can safely ignore this email.</p>
                </div>";

            try
            {
                using var message = new MailMessage
                {
                    From = new MailAddress(senderEmail.Trim(), senderName),
                    Subject = actionTitle,
                    Body = htmlBody,
                    IsBodyHtml = true
                };
                message.To.Add(actualSmtpRecipient);

                using var client = new SmtpClient(smtpHost.Trim(), smtpPort)
                {
                    EnableSsl = true,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(senderEmail.Trim(), appPassword.Replace(" ", string.Empty)),
                    Timeout = 15000
                };

                await client.SendMailAsync(message);
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "SMTP delivery failed for {Email}.", recipientEmail);
                return (false, "Gmail SMTP failed to send the code. Check your SenderEmail and 16-character Google App Password.");
            }
        }

        private static string NormalizePurpose(string? purpose)
        {
            if (string.Equals(purpose, "Register", StringComparison.OrdinalIgnoreCase))
            {
                return "Register";
            }

            if (string.Equals(purpose, "ChangePassword", StringComparison.OrdinalIgnoreCase))
            {
                return "ChangePassword";
            }

            return "Login";
        }
    }
}
