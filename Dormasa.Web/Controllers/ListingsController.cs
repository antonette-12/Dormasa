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
        [HttpGet]
        public async Task<IActionResult> WriteReview(int id)
        {
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            WriteReviewViewModel? viewModel = await _accommodationService.GetWriteReviewModelAsync(id, userId);
            if (viewModel == null)
            {
                return NotFound();
            }

            if (!viewModel.IsReviewerVerified)
            {
                TempData["RentError"] = "Please verify your ID before writing a review or leaving a rating.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(viewModel);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WriteReview(WriteReviewViewModel model)
        {
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                await PopulateReviewMetadataAsync(model, userId);
                return View(model);
            }

            var (success, errorMessage, _) = await _accommodationService.AddReviewAsync(userId, model);
            if (!success)
            {
                ModelState.AddModelError(nameof(model.Comment), errorMessage ?? "Unable to post review.");
                await PopulateReviewMetadataAsync(model, userId);
                return View(model);
            }

            TempData["ReviewSuccess"] = "Your review has been published.";
            return RedirectToAction(nameof(Details), new { id = model.AccommodationId });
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

        private async Task PopulateReviewMetadataAsync(WriteReviewViewModel model, int userId)
        {
            WriteReviewViewModel? meta = await _accommodationService.GetWriteReviewModelAsync(model.AccommodationId, userId);
            if (meta != null)
            {
                model.Listing = meta.Listing;
                model.PublicReviewerName = meta.PublicReviewerName;
                model.StayPeriodRange = meta.StayPeriodRange;
            }
        }
    }
}