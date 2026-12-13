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

        public AdminController(IAdminService adminService)
        {
            _adminService = adminService;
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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveVerification(
            int verificationId,
            string status = "Pending",
            string? role = null,
            string? q = null)
        {
            var (success, message) = await _adminService.ApproveVerificationAsync(verificationId);
            TempData[success ? "AdminSuccess" : "AdminError"] = message;
            return RedirectToAction(nameof(VerificationQueue), new { status, role, q });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectVerification(
            int verificationId,
            string? reason = null,
            string status = "Pending",
            string? role = null,
            string? q = null)
        {
            var (success, message) = await _adminService.RejectVerificationAsync(verificationId, reason);
            TempData[success ? "AdminSuccess" : "AdminError"] = message;
            return RedirectToAction(nameof(VerificationQueue), new { status, role, q });
        }
    }
}