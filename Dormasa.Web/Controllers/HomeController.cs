using System.Diagnostics;
using System.Security.Claims;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly IAccommodationService _accommodationService;

        public HomeController(IAccommodationService accommodationService)
        {
            _accommodationService = accommodationService;
        }

        [HttpGet("/Home")]
        [HttpGet("/Home/Index")]
        public async Task<IActionResult> Index([FromQuery] BrowseViewModel filter)
        {
            int? currentUserId = null;
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdClaim, out int parsedId))
            {
                currentUserId = parsedId;
            }

            BrowseViewModel viewModel = await _accommodationService.GetBrowseDataAsync(filter, currentUserId);
            return View(viewModel);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleSave(int accommodationId)
        {
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            bool isSaved = await _accommodationService.ToggleSaveAsync(userId, accommodationId);
            return Json(new { saved = isSaved });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}