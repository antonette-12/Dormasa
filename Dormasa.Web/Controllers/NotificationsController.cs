using System.Security.Claims;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationsController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet("/Notifications")]
        [HttpGet("/Notifications/Index")]
        public async Task<IActionResult> Index(string filter = "All")
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            NotificationsPageViewModel viewModel = await _notificationService.GetNotificationsPageAsync(userId, filter);
            return View(viewModel);
        }

        [HttpGet("/Notifications/Open/{id:int}")]
        public async Task<IActionResult> Open(int id)
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            string? targetUrl = await _notificationService.MarkAsReadAndGetUrlAsync(userId, id);
            if (!string.IsNullOrWhiteSpace(targetUrl) && Url != null && Url.IsLocalUrl(targetUrl))
            {
                return Redirect(targetUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("/Notifications/MarkAllAsRead")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllAsRead(string filter = "All", string? returnUrl = null)
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            await _notificationService.MarkAllAsReadAsync(userId);

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url != null && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index), new { filter });
        }

        private bool TryGetUserId(out int userId)
        {
            string? claim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out userId);
        }
    }
}