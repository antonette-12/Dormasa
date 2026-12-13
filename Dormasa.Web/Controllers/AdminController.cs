using System.Security.Claims;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly IWebHostEnvironment? _env;
        private readonly ILogger<AdminController>? _logger;

        public AdminController(
            IAdminService adminService,
            IWebHostEnvironment? env = null,
            ILogger<AdminController>? logger = null)
        {
            _adminService = adminService;
            _env = env;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> VerificationQueue(
            string status = "Pending",
            string? role = null,
            string? q = null)
        {
            AdminVerificationQueueViewModel viewModel = await _adminService.GetVerificationQueueAsync(status, role, q);
            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> ReviewVerification(int id)
        {
            AdminReviewVerificationViewModel? detail = await _adminService.GetVerificationDetailAsync(id);
            if (detail == null)
            {
                return NotFound();
            }

            detail.HasRealFrontImage = TryResolveRealImageFile(detail.FrontFilePath, out _, out _);
            detail.HasRealBackImage = TryResolveRealImageFile(detail.BackFilePath, out _, out _);
            detail.HasRealSelfieImage = TryResolveRealImageFile(detail.SelfieFilePath, out _, out _);

            string adminEmail = User?.FindFirstValue(ClaimTypes.Email) ?? "admin";
            _logger?.LogInformation(
                "Admin {AdminEmail} viewed ID verification #{VerificationId} for applicant #{UserId} at {ViewedAtUtc}",
                adminEmail,
                detail.VerificationId,
                detail.UserId,
                DateTime.UtcNow);

            return View(detail);
        }

        [HttpGet]
        public async Task<IActionResult> VerificationImage(int id, string slot)
        {
            AdminReviewVerificationViewModel? detail = await _adminService.GetVerificationDetailAsync(id);
            if (detail == null)
            {
                return NotFound();
            }

            string targetPath = slot?.ToLowerInvariant() switch
            {
                "front" => detail.FrontFilePath,
                "back" => detail.BackFilePath,
                "selfie" => detail.SelfieFilePath,
                _ => string.Empty
            };

            if (!TryResolveRealImageFile(targetPath, out string fullPath, out string contentType))
            {
                return NotFound();
            }

            return PhysicalFile(fullPath, contentType);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveVerification(
            int verificationId,
            bool checkName = false,
            bool checkFace = false,
            bool checkReadable = false,
            bool checkUnique = false,
            bool fromReviewPage = false,
            string status = "Pending",
            string? role = null,
            string? q = null)
        {
            bool allChecks = !fromReviewPage || (checkName && checkFace && checkReadable && checkUnique);
            var (success, message) = await _adminService.ApproveVerificationAsync(verificationId, allChecks);

            if (!success && fromReviewPage)
            {
                TempData["ReviewError"] = message;
                return RedirectToAction(nameof(ReviewVerification), new { id = verificationId });
            }

            TempData[success ? "AdminSuccess" : "AdminError"] = message;
            return RedirectToAction(nameof(VerificationQueue), new { status, role, q });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectVerification(
            int verificationId,
            string? reason = null,
            string? note = null,
            bool fromReviewPage = false,
            string status = "Pending",
            string? role = null,
            string? q = null)
        {
            if (fromReviewPage && string.IsNullOrWhiteSpace(reason))
            {
                TempData["ReviewError"] = "Please choose a reason for rejecting.";
                return RedirectToAction(nameof(ReviewVerification), new { id = verificationId });
            }

            var (success, message) = await _adminService.RejectVerificationAsync(verificationId, reason, note);
            TempData[success ? "AdminSuccess" : "AdminError"] = message;
            return RedirectToAction(nameof(VerificationQueue), new { status, role, q });
        }

        private bool TryResolveRealImageFile(string storedPath, out string fullPath, out string contentType)
        {
            fullPath = string.Empty;
            contentType = "image/jpeg";

            if (string.IsNullOrWhiteSpace(storedPath) || storedPath.StartsWith("seed/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string contentRoot = _env?.ContentRootPath ?? Directory.GetCurrentDirectory();
            string verificationsRoot = Path.GetFullPath(Path.Combine(contentRoot, "App_Data", "Verifications"));

            string candidate = Path.IsPathRooted(storedPath)
                ? Path.GetFullPath(storedPath)
                : Path.GetFullPath(Path.Combine(verificationsRoot, storedPath));

            if (!candidate.StartsWith(verificationsRoot, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(candidate))
            {
                return false;
            }

            string ext = Path.GetExtension(candidate).ToLowerInvariant();
            if (ext == ".png")
            {
                contentType = "image/png";
                fullPath = candidate;
                return true;
            }

            if (ext == ".jpg" || ext == ".jpeg")
            {
                contentType = "image/jpeg";
                fullPath = candidate;
                return true;
            }

            return false;
        }
    }
}