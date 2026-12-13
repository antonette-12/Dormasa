using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dormasa.Web.Services
{
    public class AdminService : IAdminService
    {
        private readonly ApplicationDbContext _db;

        public AdminService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<int> GetPendingVerificationCountAsync()
        {
            return await _db.IdVerifications.CountAsync(v => v.Status == "Pending");
        }

        public async Task<AdminVerificationQueueViewModel> GetVerificationQueueAsync(
            string? status = "Pending",
            string? role = null,
            string? searchQuery = null)
        {
            string normalizedStatus = NormalizeStatus(status);
            string normalizedRole = NormalizeRole(role);
            string trimmedSearch = searchQuery?.Trim() ?? string.Empty;

            DateTime nowUtc = DateTime.UtcNow;
            DateTime todayStartUtc = nowUtc.Date;

            int pendingCount = await _db.IdVerifications.CountAsync(v => v.Status == "Pending");
            int totalApprovedCount = await _db.IdVerifications.CountAsync(v => v.Status == "Approved");
            int totalRejectedCount = await _db.IdVerifications.CountAsync(v => v.Status == "Rejected");

            int approvedTodayCount = await _db.IdVerifications.CountAsync(v =>
                v.Status == "Approved" &&
                v.ReviewedAt.HasValue &&
                v.ReviewedAt.Value >= todayStartUtc);

            int rejectedTodayCount = await _db.IdVerifications.CountAsync(v =>
                v.Status == "Rejected" &&
                v.ReviewedAt.HasValue &&
                v.ReviewedAt.Value >= todayStartUtc);

            IQueryable<IdVerification> query = _db.IdVerifications
                .Include(v => v.User)
                .Where(v => v.Status == normalizedStatus);

            if (!string.IsNullOrEmpty(normalizedRole))
            {
                query = query.Where(v => v.User != null && v.User.Role == normalizedRole);
            }

            List<IdVerification> records = normalizedStatus == "Pending"
                ? await query.OrderByDescending(v => v.SubmittedAt).ToListAsync()
                : await query.OrderByDescending(v => v.ReviewedAt ?? v.SubmittedAt).ToListAsync();

            List<VerificationQueueItemViewModel> items = records.Select(v =>
            {
                string fullName = v.User?.FullName ?? "Applicant";
                return new VerificationQueueItemViewModel
                {
                    VerificationId = v.Id,
                    UserId = v.UserId,
                    Initials = MessagingService.ComputeInitials(fullName),
                    ApplicantShortName = AccommodationService.FormatPublicReviewerName(fullName),
                    ApplicantFullName = fullName,
                    ApplicantEmail = v.User?.Email ?? string.Empty,
                    Role = v.User?.Role ?? "Student",
                    IdType = v.IdType,
                    IsResubmitted = v.IsResubmitted,
                    SubmittedLabel = FormatRelativeTime(v.SubmittedAt, nowUtc),
                    SubmittedAtUtc = v.SubmittedAt,
                    Status = v.Status,
                    FrontFileName = Path.GetFileName(v.FrontFilePath),
                    BackFileName = Path.GetFileName(v.BackFilePath),
                    SelfieFileName = Path.GetFileName(v.SelfieFilePath),
                    RejectionReason = v.RejectionReason
                };
            }).ToList();

            if (!string.IsNullOrEmpty(trimmedSearch))
            {
                items = items.Where(i =>
                    i.ApplicantShortName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    i.ApplicantFullName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    i.ApplicantEmail.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    i.IdType.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return new AdminVerificationQueueViewModel
            {
                PendingCount = pendingCount,
                ApprovedTodayCount = approvedTodayCount,
                RejectedTodayCount = rejectedTodayCount,
                TotalApprovedCount = totalApprovedCount,
                TotalRejectedCount = totalRejectedCount,
                SelectedStatus = normalizedStatus,
                SelectedRole = normalizedRole,
                SearchQuery = trimmedSearch,
                Items = items
            };
        }

        public async Task<AdminReviewVerificationViewModel?> GetVerificationDetailAsync(int verificationId)
        {
            IdVerification? v = await _db.IdVerifications
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.Id == verificationId);

            if (v == null || v.User == null)
            {
                return null;
            }

            string fullName = v.User.FullName;

            return new AdminReviewVerificationViewModel
            {
                VerificationId = v.Id,
                UserId = v.UserId,
                ApplicantShortName = AccommodationService.FormatPublicReviewerName(fullName),
                ApplicantFullName = fullName,
                Email = v.User.Email,
                MobileNumber = string.IsNullOrWhiteSpace(v.User.MobileNumber) ? "Not provided" : v.User.MobileNumber,
                IdType = v.IdType,
                Role = v.User.Role,
                Status = v.Status,
                IsResubmitted = v.IsResubmitted,
                SubmittedLabel = FormatRelativeTime(v.SubmittedAt, DateTime.UtcNow),
                FrontFilePath = v.FrontFilePath,
                BackFilePath = v.BackFilePath,
                SelfieFilePath = v.SelfieFilePath,
                RejectionReason = v.RejectionReason
            };
        }

        public async Task<(bool Success, string Message)> ApproveVerificationAsync(
            int verificationId,
            bool allChecksConfirmed = true)
        {
            if (!allChecksConfirmed)
            {
                return (false, "Complete all four checks to approve.");
            }

            IdVerification? verification = await _db.IdVerifications
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == verificationId);

            if (verification == null || verification.User == null)
            {
                return (false, "Verification request not found.");
            }

            if (verification.Status != "Pending")
            {
                return (false, "This verification request has already been reviewed.");
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                verification.Status = "Approved";
                verification.ReviewedAt = DateTime.UtcNow;
                verification.RejectionReason = null;
                verification.User.IsIdVerified = true;

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                string shortName = AccommodationService.FormatPublicReviewerName(verification.User.FullName);
                return (true, $"Approved {shortName}'s ID verification.");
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

        public async Task<(bool Success, string Message)> RejectVerificationAsync(
            int verificationId,
            string? reason = null,
            string? note = null)
        {
            IdVerification? verification = await _db.IdVerifications
                .Include(v => v.User)
                .FirstOrDefaultAsync(v => v.Id == verificationId);

            if (verification == null || verification.User == null)
            {
                return (false, "Verification request not found.");
            }

            if (verification.Status != "Pending")
            {
                return (false, "This verification request has already been reviewed.");
            }

            string cleanReason = reason?.Trim() ?? string.Empty;
            string cleanNote = note?.Trim() ?? string.Empty;

            string combinedReason;
            if (!string.IsNullOrEmpty(cleanReason) && !string.IsNullOrEmpty(cleanNote))
            {
                combinedReason = $"{cleanReason} — {cleanNote}";
            }
            else if (!string.IsNullOrEmpty(cleanReason))
            {
                combinedReason = cleanReason;
            }
            else if (!string.IsNullOrEmpty(cleanNote))
            {
                combinedReason = cleanNote;
            }
            else
            {
                combinedReason = "Please resubmit clearer photos of your valid ID and selfie.";
            }

            if (combinedReason.Length > 300)
            {
                combinedReason = combinedReason[..300];
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                verification.Status = "Rejected";
                verification.ReviewedAt = DateTime.UtcNow;
                verification.RejectionReason = combinedReason;

                bool hasOtherApproved = await _db.IdVerifications.AnyAsync(v =>
                    v.UserId == verification.UserId &&
                    v.Id != verification.Id &&
                    v.Status == "Approved");

                if (!hasOtherApproved)
                {
                    verification.User.IsIdVerified = false;
                }

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                string shortName = AccommodationService.FormatPublicReviewerName(verification.User.FullName);
                return (true, $"Rejected {shortName}'s submission and requested a resubmission.");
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

        public static string FormatRelativeTime(DateTime timestampUtc, DateTime nowUtc)
        {
            TimeSpan diff = nowUtc - timestampUtc;
            if (diff.TotalMinutes < 1)
            {
                return "Just now";
            }

            if (diff.TotalMinutes < 60)
            {
                int mins = Math.Max(1, (int)Math.Floor(diff.TotalMinutes));
                return $"{mins} min ago";
            }

            if (diff.TotalHours < 24)
            {
                int hours = Math.Max(1, (int)Math.Floor(diff.TotalHours));
                return hours == 1 ? "1 hour ago" : $"{hours} hours ago";
            }

            if (diff.TotalHours < 48)
            {
                return "Yesterday";
            }

            int days = Math.Max(2, (int)Math.Floor(diff.TotalDays));
            return $"{days} days ago";
        }

        private static string NormalizeStatus(string? status)
        {
            if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                return "Approved";
            }

            if (string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                return "Rejected";
            }

            return "Pending";
        }

        private static string NormalizeRole(string? role)
        {
            if (string.Equals(role, "Student", StringComparison.OrdinalIgnoreCase))
            {
                return "Student";
            }

            if (string.Equals(role, "Landlord", StringComparison.OrdinalIgnoreCase))
            {
                return "Landlord";
            }

            return string.Empty;
        }
    }
}