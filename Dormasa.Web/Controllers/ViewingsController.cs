using System.Security.Claims;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Dormasa.Web.Controllers
{
    [Authorize]
    public class ViewingsController : Controller
    {
        private readonly IViewingService _viewingService;

        public ViewingsController(IViewingService viewingService)
        {
            _viewingService = viewingService;
        }

        [HttpGet("/Viewings")]
        [HttpGet("/Viewings/Index")]
        public async Task<IActionResult> Index(string tab = "Upcoming")
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            if (User.IsInRole("Landlord"))
            {
                return RedirectToAction(nameof(Bookings));
            }

            StudentViewingsViewModel viewModel = await _viewingService.GetStudentViewingsAsync(userId, tab);
            return View(viewModel);
        }

        [HttpGet("/Viewings/Book/{id:int}")]
        public async Task<IActionResult> Book(int id, int? rescheduleId = null)
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            BookViewingViewModel? viewModel = await _viewingService.GetBookViewingModelAsync(id, userId, rescheduleId);
            if (viewModel == null)
            {
                return NotFound();
            }

            return View(viewModel);
        }

        [HttpPost("/Viewings/Book")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(BookViewingInputModel input)
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message, _) = await _viewingService.SubmitViewingBookingAsync(userId, input);
            if (!success)
            {
                BookViewingViewModel? reload = await _viewingService.GetBookViewingModelAsync(
                    input.AccommodationId,
                    userId,
                    input.RescheduleBookingId);

                if (reload == null)
                {
                    return NotFound();
                }

                reload.VisitorCount = Math.Clamp(input.VisitorCount, 1, 3);
                reload.StudentNote = input.StudentNote;
                TempData["BookingError"] = message;
                return View(reload);
            }

            TempData["ViewingSuccess"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("/Viewings/Cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int bookingId, string tab = "Upcoming")
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.CancelBookingAsync(userId, bookingId, isLandlord: false);
            TempData[success ? "ViewingSuccess" : "ViewingError"] = message;
            return RedirectToAction(nameof(Index), new { tab });
        }

        [HttpPost("/Viewings/Message")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Message(int bookingId)
        {
            if (!TryGetUserId(out int userId))
            {
                return RedirectToAction("Login", "Account");
            }

            int? conversationId = await _viewingService.OpenConversationForBookingAsync(userId, bookingId);
            if (conversationId.HasValue)
            {
                return RedirectToAction("Index", "Messages", new { id = conversationId.Value });
            }

            return RedirectToAction("Index", "Messages");
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpGet("/Viewings/Bookings")]
        [HttpGet("/Landlord/Bookings")]
        public async Task<IActionResult> Bookings(string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            LandlordBookingsViewModel viewModel = await _viewingService.GetLandlordBookingsAsync(landlordId, tab);
            return View(viewModel);
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpPost("/Viewings/Confirm")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(int bookingId, string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.ConfirmBookingAsync(landlordId, bookingId);
            TempData[success ? "LandlordBookingSuccess" : "LandlordBookingError"] = message;
            return RedirectToAction(nameof(Bookings), new { tab });
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpPost("/Viewings/Decline")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int bookingId, string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.DeclineBookingAsync(landlordId, bookingId);
            TempData[success ? "LandlordBookingSuccess" : "LandlordBookingError"] = message;
            return RedirectToAction(nameof(Bookings), new { tab });
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpPost("/Viewings/LandlordCancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LandlordCancel(int bookingId, string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.CancelBookingAsync(landlordId, bookingId, isLandlord: true);
            TempData[success ? "LandlordBookingSuccess" : "LandlordBookingError"] = message;
            return RedirectToAction(nameof(Bookings), new { tab });
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpPost("/Viewings/LandlordReschedule")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LandlordReschedule(
            int bookingId,
            string newDateIso,
            string newTimeSlot,
            string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.RescheduleByLandlordAsync(landlordId, bookingId, newDateIso, newTimeSlot);
            TempData[success ? "LandlordBookingSuccess" : "LandlordBookingError"] = message;
            return RedirectToAction(nameof(Bookings), new { tab });
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpPost("/Viewings/UpdateHours")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateHours(
            int startHour,
            int endHour,
            bool isSundayOpen = false,
            int visitLengthMinutes = 30,
            int slotsPerHour = 1,
            string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.UpdateViewingHoursAsync(
                landlordId,
                startHour,
                endHour,
                isSundayOpen,
                visitLengthMinutes,
                slotsPerHour);

            TempData[success ? "LandlordBookingSuccess" : "LandlordBookingError"] = message;
            return RedirectToAction(nameof(Bookings), new { tab });
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpPost("/Viewings/AddBlockedDate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddBlockedDate(string blockedDateIso, string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.AddBlockedDateAsync(landlordId, blockedDateIso);
            TempData[success ? "LandlordBookingSuccess" : "LandlordBookingError"] = message;
            return RedirectToAction(nameof(Bookings), new { tab });
        }

        [Authorize(Roles = "Landlord,Admin")]
        [HttpPost("/Viewings/RemoveBlockedDate")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveBlockedDate(string blockedDateIso, string tab = "Upcoming")
        {
            if (!TryGetUserId(out int landlordId))
            {
                return RedirectToAction("Login", "Account");
            }

            var (success, message) = await _viewingService.RemoveBlockedDateAsync(landlordId, blockedDateIso);
            TempData[success ? "LandlordBookingSuccess" : "LandlordBookingError"] = message;
            return RedirectToAction(nameof(Bookings), new { tab });
        }

        private bool TryGetUserId(out int userId)
        {
            string? claim = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out userId);
        }
    }
}