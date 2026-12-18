using System.Security.Claims;
using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly ApplicationDbContext? _db;
        private readonly IWebHostEnvironment? _env;
        private readonly ILogger<AdminController>? _logger;

        public AdminController(
            IAdminService adminService,
            ApplicationDbContext? db = null,
            IWebHostEnvironment? env = null,
            ILogger<AdminController>? logger = null)
        {
            _adminService = adminService;
            _db = db;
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

            detail.HasRealFrontImage = TryResolveRealImageFile(detail.FrontFilePath, detail.UserId, out _, out _);
            detail.HasRealBackImage = TryResolveRealImageFile(detail.BackFilePath, detail.UserId, out _, out _);
            detail.HasRealSelfieImage = TryResolveRealImageFile(detail.SelfieFilePath, detail.UserId, out _, out _);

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

            if (!TryResolveRealImageFile(targetPath, detail.UserId, out string fullPath, out string contentType))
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

        [HttpGet("/Admin/Listings")]
        public async Task<IActionResult> Listings(
            string status = "All",
            int? universityId = null,
            string? type = null,
            string? q = null,
            int page = 1)
        {
            AdminListingsViewModel viewModel = await _adminService.GetAdminListingsAsync(
                status,
                universityId,
                type,
                q,
                page,
                pageSize: 6);

            return View(viewModel);
        }

        [HttpGet("/Admin/ViewListing/{id:int}")]
        public async Task<IActionResult> ViewListing(int id)
        {
            if (_db == null)
            {
                return RedirectToAction("Details", "Listings", new { id });
            }

            Accommodation? listing = await _db.Accommodations
                .Include(a => a.University)
                .Include(a => a.Landlord)
                .Include(a => a.Reviews)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (listing == null)
            {
                return NotFound();
            }

            List<string> amenities = (listing.AmenitiesCsv ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            List<TenantReview> orderedReviews = listing.Reviews
                .Where(r => r.ModerationStatus != "Removed")
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            var detailModel = new ListingDetailsViewModel
            {
                Listing = listing,
                Amenities = amenities,
                Reviews = orderedReviews,
                ReviewSort = "Newest",
                StarCounts = AccommodationService.ComputeStarBreakdown(listing.ReviewCount, listing.AverageRating, orderedReviews),
                IsSaved = false,
                HasPendingRentRequest = false,
                LandlordInitials = MessagingService.ComputeInitials(listing.Landlord?.FullName ?? "L")
            };

            return View("~/Views/Listings/Details.cshtml", detailModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePauseListing(
            int accommodationId,
            string status = "All",
            int? universityId = null,
            string? type = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.TogglePauseListingAsync(accommodationId);
            TempData[success ? "AdminListingSuccess" : "AdminListingError"] = message;
            return RedirectToAction(nameof(Listings), new { status, universityId, type, q, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResolveListingReport(
            int accommodationId,
            string decision = "Dismiss",
            string status = "All",
            int? universityId = null,
            string? type = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.ResolveListingReportAsync(accommodationId, decision);
            TempData[success ? "AdminListingSuccess" : "AdminListingError"] = message;
            return RedirectToAction(nameof(Listings), new { status, universityId, type, q, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FlagListingReported(
            int accommodationId,
            string? reason = null,
            string status = "All",
            int? universityId = null,
            string? type = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.FlagListingReportedAsync(accommodationId, reason);
            TempData[success ? "AdminListingSuccess" : "AdminListingError"] = message;
            return RedirectToAction(nameof(Listings), new { status, universityId, type, q, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteListing(
            int accommodationId,
            string status = "All",
            int? universityId = null,
            string? type = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.DeleteListingAsAdminAsync(accommodationId);
            TempData[success ? "AdminListingSuccess" : "AdminListingError"] = message;
            return RedirectToAction(nameof(Listings), new { status, universityId, type, q, page });
        }

        [HttpGet("/Admin/Reviews")]
        public async Task<IActionResult> Reviews(
            string status = "All",
            int? rating = null,
            string? q = null,
            int page = 1)
        {
            AdminReviewsViewModel viewModel = await _adminService.GetAdminReviewsAsync(
                status,
                rating,
                q,
                page,
                pageSize: 6);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KeepReview(
            int reviewId,
            string status = "All",
            int? rating = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.KeepReviewAsync(reviewId);
            TempData[success ? "AdminReviewSuccess" : "AdminReviewError"] = message;
            return RedirectToAction(nameof(Reviews), new { status, rating, q, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveReview(
            int reviewId,
            string? reason = null,
            string? note = null,
            string status = "All",
            int? rating = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.RemoveReviewAsync(reviewId, reason, note);
            TempData[success ? "AdminReviewSuccess" : "AdminReviewError"] = message;
            return RedirectToAction(nameof(Reviews), new { status, rating, q, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreReview(
            int reviewId,
            string status = "All",
            int? rating = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.RestoreReviewAsync(reviewId);
            TempData[success ? "AdminReviewSuccess" : "AdminReviewError"] = message;
            return RedirectToAction(nameof(Reviews), new { status, rating, q, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FlagReviewReported(
            int reviewId,
            string status = "All",
            int? rating = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.FlagReviewReportedAsync(reviewId);
            TempData[success ? "AdminReviewSuccess" : "AdminReviewError"] = message;
            return RedirectToAction(nameof(Reviews), new { status, rating, q, page });
        }

        [HttpGet("/Admin/Users")]
        public async Task<IActionResult> Users(
            string tab = "All",
            string? verification = null,
            string? q = null,
            int page = 1)
        {
            AdminUsersViewModel viewModel = await _adminService.GetAdminUsersAsync(
                tab,
                verification,
                q,
                page,
                pageSize: 6);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuspendUser(
            int userId,
            string? reason = null,
            string? internalNote = null,
            string tab = "All",
            string? verification = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.SuspendUserAsync(userId, reason, internalNote);
            TempData[success ? "AdminUserSuccess" : "AdminUserError"] = message;
            return RedirectToAction(nameof(Users), new { tab, verification, q, page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreUser(
            int userId,
            string tab = "All",
            string? verification = null,
            string? q = null,
            int page = 1)
        {
            var (success, message) = await _adminService.RestoreUserAsync(userId);
            TempData[success ? "AdminUserSuccess" : "AdminUserError"] = message;
            return RedirectToAction(nameof(Users), new { tab, verification, q, page });
        }

        private bool TryResolveRealImageFile(string storedPath, int userId, out string fullPath, out string contentType)
        {
            fullPath = string.Empty;
            contentType = "image/jpeg";

            if (string.IsNullOrWhiteSpace(storedPath) ||
                storedPath.StartsWith("seed/", StringComparison.OrdinalIgnoreCase) ||
                storedPath.StartsWith("verified/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string contentRoot = _env?.ContentRootPath ?? Directory.GetCurrentDirectory();
            string verificationsRoot = Path.GetFullPath(Path.Combine(contentRoot, "App_Data", "Verifications"));

            string candidate = Path.IsPathRooted(storedPath)
                ? Path.GetFullPath(storedPath)
                : Path.GetFullPath(Path.Combine(verificationsRoot, storedPath));

            if (!System.IO.File.Exists(candidate) && userId > 0)
            {
                string userScopedCandidate = Path.GetFullPath(
                    Path.Combine(verificationsRoot, userId.ToString(), Path.GetFileName(storedPath)));

                if (System.IO.File.Exists(userScopedCandidate))
                {
                    candidate = userScopedCandidate;
                }
            }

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