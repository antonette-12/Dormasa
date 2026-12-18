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
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;
        private readonly IEmailVerificationService? _emailVerificationService;
        private readonly IVerificationService? _verificationService;
        private readonly IWebHostEnvironment? _env;

        public AccountController(
            IAuthService authService,
            IEmailVerificationService? emailVerificationService = null,
            IVerificationService? verificationService = null,
            IWebHostEnvironment? env = null)
        {
            _authService = authService;
            _emailVerificationService = emailVerificationService;
            _verificationService = verificationService;
            _env = env;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User?.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("VerificationQueue", "Admin");
                }
                if (User.IsInRole("Landlord"))
                {
                    return RedirectToAction("Dashboard", "Landlord");
                }
                return RedirectToAction("Index", "Home");
            }

            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendVerificationCode(string? email, string? purpose)
        {
            if (_emailVerificationService == null)
            {
                return Json(new { success = false, message = "Email verification service is unavailable.", cooldownSeconds = 0 });
            }

            var (success, message, cooldownSeconds) = await _emailVerificationService.SendVerificationCodeAsync(
                email ?? string.Empty,
                purpose ?? "Login");

            return Json(new
            {
                success,
                message,
                cooldownSeconds
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            AppUser? user = await _authService.AuthenticateAsync(model.Email, model.Password);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(model);
            }

            if (_emailVerificationService != null)
            {
                var (codeValid, codeError) = await _emailVerificationService.VerifyCodeAsync(
                    model.Email,
                    model.VerificationCode,
                    "Login",
                    consumeOnMatch: true);

                if (!codeValid)
                {
                    ModelState.AddModelError(nameof(model.VerificationCode), codeError ?? "Invalid email verification code.");
                    return View(model);
                }
            }

            await SignInUserAsync(user, model.RememberMe);

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url != null && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            if (user.Role == "Admin")
            {
                return RedirectToAction("VerificationQueue", "Admin");
            }

            if (user.Role == "Landlord")
            {
                return RedirectToAction("Dashboard", "Landlord");
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User?.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("VerificationQueue", "Admin");
                }
                if (User.IsInRole("Landlord"))
                {
                    return RedirectToAction("Dashboard", "Landlord");
                }
                return RedirectToAction("Index", "Home");
            }

            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (_emailVerificationService != null)
            {
                var (codeValid, codeError) = await _emailVerificationService.VerifyCodeAsync(
                    model.Email,
                    model.VerificationCode,
                    "Register",
                    consumeOnMatch: false);

                if (!codeValid)
                {
                    ModelState.AddModelError(nameof(model.VerificationCode), codeError ?? "Invalid email verification code.");
                    return View(model);
                }
            }

            var (success, errorMessage, user) = await _authService.RegisterAsync(model);
            if (!success || user == null)
            {
                ModelState.AddModelError(string.Empty, errorMessage ?? "Unable to create account.");
                return View(model);
            }

            if (_emailVerificationService != null)
            {
                await _emailVerificationService.VerifyCodeAsync(
                    model.Email,
                    model.VerificationCode,
                    "Register",
                    consumeOnMatch: true);
            }

            await SignInUserAsync(user, rememberMe: false);
            return RedirectToAction(nameof(VerifyIdentity));
        }

        [Authorize]
        [HttpGet]
        public IActionResult VerifyIdentity()
        {
            return View(new VerifyIdentityViewModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyIdentity(VerifyIdentityViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId) || _verificationService == null)
            {
                return RedirectToAction(nameof(Login));
            }

            string storageRoot = Path.Combine(
                _env?.ContentRootPath ?? Directory.GetCurrentDirectory(),
                "App_Data",
                "Verifications");

            var (success, errorMessage, _) = await _verificationService.SubmitVerificationAsync(userId, model, storageRoot);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, errorMessage ?? "Unable to submit verification.");
                return View(model);
            }

            TempData["VerificationSubmitted"] = "Your ID has been submitted for verification.";
            if (User?.IsInRole("Landlord") == true)
            {
                return RedirectToAction("Dashboard", "Landlord");
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        protected virtual async Task SignInUserAsync(AppUser user, bool rememberMe)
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

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = rememberMe
                    ? DateTimeOffset.UtcNow.AddDays(14)
                    : DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authProperties);
        }
    }
}
