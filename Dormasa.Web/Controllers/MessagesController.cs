using System.Security.Claims;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    [Authorize]
    public class MessagesController : Controller
    {
        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png"
        };

        private readonly IMessagingService _messagingService;
        private readonly IWebHostEnvironment? _env;

        public MessagesController(IMessagingService messagingService, IWebHostEnvironment? env = null)
        {
            _messagingService = messagingService;
            _env = env;
        }

        [HttpGet("/Messages")]
        [HttpGet("/Messages/Index")]
        public async Task<IActionResult> Index(int? id = null, string? q = null, bool unread = false, bool markRead = false)
        {
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            MessagesViewModel viewModel = await _messagingService.GetInboxAsync(userId, id, q, unread, markRead);
            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int conversationId, string? content, IFormFile? attachment = null)
        {
            string? userIdClaim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            string? attachmentUrl = null;
            if (attachment != null && attachment.Length > 0 && attachment.Length <= 5 * 1024 * 1024)
            {
                string ext = Path.GetExtension(attachment.FileName);
                if (!string.IsNullOrWhiteSpace(ext) && AllowedImageExtensions.Contains(ext))
                {
                    string webRoot = _env?.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                    string folder = Path.Combine(webRoot, "uploads", "messages");
                    Directory.CreateDirectory(folder);

                    string fileName = $"msg_{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
                    string fullPath = Path.Combine(folder, fileName);

                    await using var stream = new FileStream(fullPath, FileMode.Create);
                    await attachment.CopyToAsync(stream);
                    attachmentUrl = $"/uploads/messages/{fileName}";
                }
            }

            await _messagingService.SendMessageAsync(userId, conversationId, content ?? string.Empty, attachmentUrl);
            return RedirectToAction(nameof(Index), new { id = conversationId });
        }
    }
}