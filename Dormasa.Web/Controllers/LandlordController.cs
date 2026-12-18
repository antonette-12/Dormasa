using System.Security.Claims;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    [Authorize(Roles = "Landlord,Admin")]
    public class LandlordController : Controller
    {
        private readonly ILandlordService _landlordService;
        private readonly IWebHostEnvironment? _env;

        public LandlordController(ILandlordService landlordService, IWebHostEnvironment? env = null)
        {
            _landlordService = landlordService;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            LandlordDashboardViewModel viewModel = await _landlordService.GetDashboardAsync(landlordId);
            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> PostListing(int? id = null)
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            PostListingViewModel? viewModel = await _landlordService.GetPostListingModelAsync(landlordId, id);
            if (viewModel == null)
            {
                return NotFound();
            }

            if (viewModel.Address == "Address pending")
            {
                viewModel.Address = string.Empty;
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PostListing(PostListingViewModel model)
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            string webRoot = _env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var (success, errorMessage, saved) = await _landlordService.SaveListingAsync(landlordId, model, webRoot);

            if (!success || saved == null)
            {
                PostListingViewModel? meta = await _landlordService.GetPostListingModelAsync(landlordId);
                model.Universities = meta?.Universities ?? new();
                model.IsLandlordVerified = meta?.IsLandlordVerified ?? true;
                ModelState.AddModelError(string.Empty, errorMessage ?? "Unable to save listing.");
                return View(model);
            }

            TempData["DashboardSuccess"] = saved.ListingStatus == "Draft"
                ? $"Saved \"{saved.Title}\" as a draft."
                : $"Published \"{saved.Title}\" successfully!";

            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveRequest(int requestId)
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _landlordService.ApproveRequestAsync(landlordId, requestId);
            TempData[success ? "DashboardSuccess" : "DashboardError"] = message;
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeclineRequest(int requestId)
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _landlordService.DeclineRequestAsync(landlordId, requestId);
            TempData[success ? "DashboardSuccess" : "DashboardError"] = message;
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MessageStudent(int requestId)
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            int? conversationId = await _landlordService.OpenConversationForRequestAsync(landlordId, requestId);
            if (conversationId.HasValue)
            {
                return RedirectToAction("Index", "Messages", new { id = conversationId.Value });
            }

            return RedirectToAction("Index", "Messages");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleDraft(int id)
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            bool toggled = await _landlordService.ToggleDraftStatusAsync(landlordId, id);
            if (!toggled)
            {
                TempData["DashboardError"] = "Please verify your ID before publishing a listing.";
            }
            return RedirectToAction(nameof(Dashboard));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteListing(int id)
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            bool deleted = await _landlordService.DeleteListingAsync(landlordId, id);
            if (deleted)
            {
                TempData["DashboardSuccess"] = "Listing deleted.";
            }

            return RedirectToAction(nameof(Dashboard));
        }

        private bool TryGetUserId(out int userId)
        {
            string? claim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out userId);
        }
    }
}