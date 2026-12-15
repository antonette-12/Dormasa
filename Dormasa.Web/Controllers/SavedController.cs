using System.Security.Claims;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    [Authorize]
    public class SavedController : Controller
    {
        private readonly IAccommodationService _accommodationService;

        public SavedController(IAccommodationService accommodationService)
        {
            _accommodationService = accommodationService;
        }

        [HttpGet("/Saved")]
        [HttpGet("/Saved/Index")]
        public async Task<IActionResult> Index(string status = "All", string sort = "Recent")
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            SavedPlacesViewModel viewModel = await _accommodationService.GetSavedPlacesAsync(userId, status, sort);
            return View(viewModel);
        }

        [HttpPost("/Saved/Remove")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int accommodationId)
        {
            if (!TryGetUserId(out int userId))
            {
                return Unauthorized();
            }

            bool stillSaved = await _accommodationService.ToggleSaveAsync(userId, accommodationId);

            if (stillSaved)
            {
                await _accommodationService.ToggleSaveAsync(userId, accommodationId);
            }

            return Json(new { removed = true });
        }

        private bool TryGetUserId(out int userId)
        {
            string? claim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out userId);
        }
    }
}