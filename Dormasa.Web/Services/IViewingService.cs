using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;

namespace Dormasa.Web.Services
{
    public interface IViewingService
    {
        Task<int> GetPendingCountForLandlordAsync(int landlordId);

        Task<BookViewingViewModel?> GetBookViewingModelAsync(
            int accommodationId,
            int currentUserId,
            int? rescheduleBookingId = null);

        Task<(bool Success, string Message, ViewingBooking? Booking)> SubmitViewingBookingAsync(
            int studentId,
            BookViewingInputModel input);

        Task<StudentViewingsViewModel> GetStudentViewingsAsync(
            int studentId,
            string? tab = "Upcoming");

        Task<LandlordBookingsViewModel> GetLandlordBookingsAsync(
            int landlordId,
            string? tab = "Upcoming");

        Task<(bool Success, string Message)> ConfirmBookingAsync(int landlordId, int bookingId);

        Task<(bool Success, string Message)> DeclineBookingAsync(int landlordId, int bookingId);

        Task<(bool Success, string Message)> CancelBookingAsync(int userId, int bookingId, bool isLandlord);

        Task<(bool Success, string Message)> RescheduleByLandlordAsync(
            int landlordId,
            int bookingId,
            string newDateIso,
            string newTimeSlot);

        Task<(bool Success, string Message)> UpdateViewingHoursAsync(
            int landlordId,
            int startHour,
            int endHour,
            bool isSundayOpen,
            int visitLengthMinutes,
            int slotsPerHour);

        Task<(bool Success, string Message)> AddBlockedDateAsync(int landlordId, string blockedDateIso);

        Task<(bool Success, string Message)> RemoveBlockedDateAsync(int landlordId, string blockedDateIso);

        Task<int?> OpenConversationForBookingAsync(int currentUserId, int bookingId);
    }
}