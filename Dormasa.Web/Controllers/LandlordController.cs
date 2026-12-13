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

        public LandlordController(ILandlordService landlordService)
        {
            _landlordService = landlordService;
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

            await _landlordService.ToggleDraftStatusAsync(landlordId, id);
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