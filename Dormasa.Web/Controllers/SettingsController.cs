using System.Security.Claims;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    [Authorize]
    public class SettingsController : Controller
    {
        private readonly ISettingsService _settingsService;
        private readonly IEmailVerificationService? _emailVerificationService;
        private readonly IWebHostEnvironment? _env;

        public SettingsController(
            ISettingsService settingsService,
            IEmailVerificationService? emailVerificationService = null,
            IWebHostEnvironment? env = null)
        {
            _settingsService = settingsService;
            _emailVerificationService = emailVerificationService;
            _env = env;
        }

        [HttpGet("/Settings")]
        [HttpGet("/Settings/Index")]
        public async Task<IActionResult> Index()
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            SettingsViewModel? viewModel = await _settingsService.GetSettingsAsync(userId);
            if (viewModel == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View(viewModel);
        }

        [HttpPost("/Settings/UpdateProfile")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UpdateProfileInputModel input)
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            string webRoot = _env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var (success, message, updatedUser) = await _settingsService.UpdateProfileAsync(userId, input, webRoot);

            if (success && updatedUser != null)
            {
                await RefreshUserClaimsAsync(updatedUser);
            }

            TempData[success ? "ProfileSuccess" : "ProfileError"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("/Settings/SendPasswordCode")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendPasswordCode()
        {
            if (!TryGetUserId(out int userId))
            {
                return Unauthorized();
            }

            if (_emailVerificationService == null)
            {
                return Json(new { success = false, message = "Email verification service is unavailable.", cooldownSeconds = 0 });
            }

            SettingsViewModel? settings = await _settingsService.GetSettingsAsync(userId);
            if (settings == null || string.IsNullOrWhiteSpace(settings.Email))
            {
                return Json(new { success = false, message = "Account email not found.", cooldownSeconds = 0 });
            }

            var (success, message, cooldownSeconds) = await _emailVerificationService.SendVerificationCodeAsync(
                settings.Email,
                "ChangePassword");

            return Json(new
            {
                success,
                message,
                cooldownSeconds
            });
        }

        [HttpPost("/Settings/UpdatePassword")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePassword(ChangePasswordInputModel input)
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _settingsService.UpdatePasswordAsync(userId, input);
            TempData[success ? "PasswordSuccess" : "PasswordError"] = message;
            return Redirect(Url.Action(nameof(Index)) + "#section-security");
        }

        [HttpPost("/Settings/UpdateNotifications")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNotifications(
            bool notifyNewMessages,
            bool notifyRentalUpdates,
            bool notifyTips)
        {
            if (!TryGetUserId(out int userId))
            {
                return Unauthorized();
            }

            bool ok = await _settingsService.UpdateNotificationsAsync(
                userId,
                notifyNewMessages,
                notifyRentalUpdates,
                notifyTips);

            return Json(new { success = ok });
        }

        [HttpPost("/Settings/DeleteAccount")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount()
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _settingsService.DeleteAccountAsync(userId);
            if (!success)
            {
                TempData["ProfileError"] = message;
                return RedirectToAction(nameof(Index));
            }

            if (HttpContext?.RequestServices?.GetService(typeof(IAuthenticationService)) != null)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }

            return RedirectToAction("Login", "Account");
        }

        private bool TryGetUserId(out int userId)
        {
            string? claim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out userId);
        }

        private async Task RefreshUserClaimsAsync(AppUser user)
        {
            if (HttpContext?.RequestServices?.GetService(typeof(IAuthenticationService)) == null)
            {
                return;
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("IsIdVerified", user.IsIdVerified.ToString()),
                new Claim("ProfilePhotoUrl", user.ProfilePhotoUrl ?? string.Empty)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
                });
        }
    }
}