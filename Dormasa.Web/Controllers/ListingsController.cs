using System.Security.Claims;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    public class ListingsController : Controller
    {
        private readonly IAccommodationService _accommodationService;
        private readonly IMessagingService _messagingService;

        public ListingsController(
            IAccommodationService accommodationService,
            IMessagingService messagingService)
        {
            _accommodationService = accommodationService;
            _messagingService = messagingService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, string reviewSort = "Newest")
        {
            int? currentUserId = null;
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdClaim, out int parsedId))
            {
                currentUserId = parsedId;
            }

            ListingDetailsViewModel? viewModel = await _accommodationService.GetListingDetailsAsync(
                id,
                currentUserId,
                reviewSort);

            if (viewModel == null)
            {
                return NotFound();
            }

            return View(viewModel);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestToRent(int id)
        {
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _accommodationService.SubmitRentalRequestAsync(userId, id);
            TempData[success ? "RentSuccess" : "RentError"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MessageLandlord(int id)
        {
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            int? conversationId = await _messagingService.GetOrCreateConversationAsync(userId, id);
            if (conversationId.HasValue)
            {
                return RedirectToAction("Index", "Messages", new { id = conversationId.Value });
            }

            return RedirectToAction("Index", "Messages");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkHelpful(int reviewId)
        {
            int? count = await _accommodationService.MarkReviewHelpfulAsync(reviewId);
            if (!count.HasValue)
            {
                return NotFound();
            }

            return Json(new { helpfulCount = count.Value });
        }
    }
}