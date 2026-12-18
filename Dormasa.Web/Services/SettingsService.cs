using System.Globalization;
using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dormasa.Web.Services
{
    public class SettingsService : ISettingsService
    {
        private const long MaxPhotoBytes = 5 * 1024 * 1024;
        private static readonly HashSet<string> AllowedPhotoExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png"
        };

        private readonly ApplicationDbContext _db;
        private readonly IAuthService _authService;
        private readonly IEmailVerificationService? _emailVerificationService;

        public SettingsService(
            ApplicationDbContext db,
            IAuthService authService,
            IEmailVerificationService? emailVerificationService = null)
        {
            _db = db;
            _authService = authService;
            _emailVerificationService = emailVerificationService;
        }

        public async Task<SettingsViewModel?> GetSettingsAsync(int userId)
        {
            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return null;
            }

            List<University> universities = await _db.Universities
                .OrderBy(u => u.Id)
                .ToListAsync();

            int? selectedUniversityId = user.PreferredUniversityId;
            if (!selectedUniversityId.HasValue && user.Role == "Student")
            {
                selectedUniversityId = universities
                    .FirstOrDefault(u => u.ShortName == "PUP Sta. Mesa")?.Id
                    ?? universities.FirstOrDefault()?.Id;
            }

            IdVerification? latestVerification = await _db.IdVerifications
                .Where(v => v.UserId == userId)
                .OrderByDescending(v => v.SubmittedAt)
                .FirstOrDefaultAsync();

            IdVerification? latestApproved = await _db.IdVerifications
                .Where(v => v.UserId == userId && v.Status == "Approved")
                .OrderByDescending(v => v.ReviewedAt ?? v.SubmittedAt)
                .FirstOrDefaultAsync();

            string verificationStatus;
            string verifiedIdType = "Valid ID";
            string approvedDateLabel = user.CreatedAt.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
            string? rejectionReason = null;

            if (user.IsIdVerified)
            {
                verificationStatus = "Approved";
                if (latestApproved != null)
                {
                    verifiedIdType = latestApproved.IdType;
                    DateTime approvedDt = (latestApproved.ReviewedAt ?? latestApproved.SubmittedAt).ToLocalTime();
                    approvedDateLabel = approvedDt.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
                }
            }
            else if (latestVerification != null)
            {
                verificationStatus = latestVerification.Status;
                verifiedIdType = latestVerification.IdType;
                rejectionReason = latestVerification.RejectionReason;
            }
            else
            {
                verificationStatus = "None";
            }

            return new SettingsViewModel
            {
                UserId = user.Id,
                Initials = MessagingService.ComputeInitials(user.FullName),
                ProfilePhotoUrl = user.ProfilePhotoUrl,
                Role = user.Role,
                FullName = user.FullName,
                Email = user.Email,
                MobileNumber = user.MobileNumber ?? string.Empty,
                PreferredUniversityId = selectedUniversityId,
                Universities = universities,
                IsIdVerified = user.IsIdVerified,
                VerificationStatus = verificationStatus,
                VerifiedIdType = verifiedIdType,
                ApprovedDateLabel = approvedDateLabel,
                RejectionReason = rejectionReason,
                NotifyNewMessages = user.NotifyNewMessages,
                NotifyRentalUpdates = user.NotifyRentalUpdates,
                NotifyTips = user.NotifyTips
            };
        }

        public async Task<(bool Success, string Message, AppUser? UpdatedUser)> UpdateProfileAsync(
            int userId,
            UpdateProfileInputModel input,
            string webRootPath)
        {
            if (input == null)
            {
                return (false, "Invalid profile submission.", null);
            }

            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return (false, "Account not found.", null);
            }

            string trimmedName = (input.FullName ?? string.Empty).Trim();
            if (trimmedName.Length < 2)
            {
                return (false, "Full name must be at least 2 characters.", null);
            }

            string normalizedEmail = (input.Email ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(normalizedEmail) || !normalizedEmail.Contains('@'))
            {
                return (false, "Enter a valid email address.", null);
            }

            bool emailTaken = await _db.Users
                .AnyAsync(u => u.Id != userId && u.Email.ToLower() == normalizedEmail);

            if (emailTaken)
            {
                return (false, "That email address is already used by another account.", null);
            }

            string? newPhotoUrl = user.ProfilePhotoUrl;

            if (input.PhotoFile != null && input.PhotoFile.Length > 0)
            {
                if (input.PhotoFile.Length > MaxPhotoBytes)
                {
                    return (false, "Profile photo must be 5 MB or smaller.", null);
                }

                string ext = Path.GetExtension(input.PhotoFile.FileName);
                if (string.IsNullOrWhiteSpace(ext) || !AllowedPhotoExtensions.Contains(ext))
                {
                    return (false, "Profile photo must be a JPG or PNG image.", null);
                }

                string avatarDir = Path.Combine(webRootPath, "uploads", "avatars");
                Directory.CreateDirectory(avatarDir);

                string fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
                string fullSavePath = Path.Combine(avatarDir, fileName);

                await using (var stream = new FileStream(fullSavePath, FileMode.Create))
                {
                    await input.PhotoFile.CopyToAsync(stream);
                }

                newPhotoUrl = $"/uploads/avatars/{fileName}";
            }
            else if (input.RemovePhoto)
            {
                newPhotoUrl = null;
            }

            bool nameChanged = !string.Equals(user.FullName.Trim(), trimmedName, StringComparison.OrdinalIgnoreCase);
            bool requiredReverification = false;

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                user.FullName = trimmedName;
                user.Email = normalizedEmail;
                user.MobileNumber = string.IsNullOrWhiteSpace(input.MobileNumber)
                    ? null
                    : input.MobileNumber.Trim();
                user.ProfilePhotoUrl = newPhotoUrl;
                user.PreferredUniversityId = input.PreferredUniversityId.HasValue && input.PreferredUniversityId.Value > 0
                    ? input.PreferredUniversityId.Value
                    : null;

                if (nameChanged && user.IsIdVerified && user.Role != "Admin")
                {
                    user.IsIdVerified = false;
                    requiredReverification = true;
                }

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                string msg = requiredReverification
                    ? "Profile updated. Because your name changed, please verify your ID again."
                    : "Your profile changes have been saved.";

                return (true, msg, user);
            }
            catch
            {
                if (tx != null)
                {
                    await tx.RollbackAsync();
                }
                throw;
            }
            finally
            {
                if (tx != null)
                {
                    await tx.DisposeAsync();
                }
            }
        }

        public async Task<(bool Success, string Message)> UpdatePasswordAsync(
            int userId,
            ChangePasswordInputModel input)
        {
            if (input == null)
            {
                return (false, "Invalid password request.");
            }

            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return (false, "Account not found.");
            }

            if (!_authService.VerifyPassword(input.CurrentPassword ?? string.Empty, user.PasswordHash))
            {
                return (false, "Your current password is incorrect.");
            }

            string newPwd = input.NewPassword ?? string.Empty;
            bool hasLetter = newPwd.Any(char.IsLetter);
            bool hasNumber = newPwd.Any(char.IsDigit);

            if (newPwd.Length < 8 || !hasLetter || !hasNumber)
            {
                return (false, "New password must be at least 8 characters, with a letter and a number.");
            }

            if (!string.Equals(newPwd, input.ConfirmNewPassword, StringComparison.Ordinal))
            {
                return (false, "New password and confirmation do not match.");
            }

            if (_emailVerificationService != null)
            {
                var (codeValid, codeError) = await _emailVerificationService.VerifyCodeAsync(
                    user.Email,
                    input.VerificationCode,
                    "ChangePassword",
                    consumeOnMatch: true);

                if (!codeValid)
                {
                    return (false, codeError ?? "Enter a valid 6-digit email verification code to change your password.");
                }
            }

            user.PasswordHash = _authService.HashPassword(newPwd);
            await _db.SaveChangesAsync();

            return (true, "Your password has been updated.");
        }

        public async Task<bool> UpdateNotificationsAsync(
            int userId,
            bool notifyNewMessages,
            bool notifyRentalUpdates,
            bool notifyTips)
        {
            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return false;
            }

            user.NotifyNewMessages = notifyNewMessages;
            user.NotifyRentalUpdates = notifyRentalUpdates;
            user.NotifyTips = notifyTips;

            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Success, string Message)> DeleteAccountAsync(int userId)
        {
            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return (false, "Account not found.");
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                List<int> ownedAccommodationIds = await _db.Accommodations
                    .Where(a => a.LandlordId == userId)
                    .Select(a => a.Id)
                    .ToListAsync();

                List<Conversation> linkedConversations = await _db.Conversations
                    .Where(c =>
                        c.StudentId == userId ||
                        c.LandlordId == userId ||
                        (c.AccommodationId.HasValue && ownedAccommodationIds.Contains(c.AccommodationId.Value)))
                    .ToListAsync();

                List<int> linkedConvIds = linkedConversations.Select(c => c.Id).ToList();

                List<ChatMessage> linkedMessages = await _db.ChatMessages
                    .Where(m => m.SenderId == userId || linkedConvIds.Contains(m.ConversationId))
                    .ToListAsync();

                if (linkedMessages.Count > 0)
                {
                    _db.ChatMessages.RemoveRange(linkedMessages);
                }

                if (linkedConversations.Count > 0)
                {
                    _db.Conversations.RemoveRange(linkedConversations);
                }

                List<RentalRequest> linkedRequests = await _db.RentalRequests
                    .Where(r => r.StudentId == userId || ownedAccommodationIds.Contains(r.AccommodationId))
                    .ToListAsync();

                if (linkedRequests.Count > 0)
                {
                    _db.RentalRequests.RemoveRange(linkedRequests);
                }

                List<ViewingBooking> linkedViewings = await _db.ViewingBookings
                    .Where(v => v.StudentId == userId || v.LandlordId == userId || ownedAccommodationIds.Contains(v.AccommodationId))
                    .ToListAsync();

                if (linkedViewings.Count > 0)
                {
                    _db.ViewingBookings.RemoveRange(linkedViewings);
                }

                if (ownedAccommodationIds.Count > 0)
                {
                    List<Accommodation> ownedListings = await _db.Accommodations
                        .Where(a => a.LandlordId == userId)
                        .ToListAsync();
                    _db.Accommodations.RemoveRange(ownedListings);
                }

                _db.Users.Remove(user);
                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                return (true, "Your account has been permanently deleted.");
            }
            catch
            {
                if (tx != null)
                {
                    await tx.RollbackAsync();
                }
                throw;
            }
            finally
            {
                if (tx != null)
                {
                    await tx.DisposeAsync();
                }
            }
        }
    }
}