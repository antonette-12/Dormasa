using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Dormasa.Web.Services
{
    public class VerificationService : IVerificationService
    {
        public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".pdf"
        };

        private readonly ApplicationDbContext _db;

        public VerificationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public string? ValidateFile(IFormFile? file, string fieldLabel)
        {
            if (file == null || file.Length == 0)
            {
                return $"{fieldLabel} is required.";
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return $"{fieldLabel} must be 5 MB or smaller.";
            }

            string ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
            {
                return $"{fieldLabel} must be a JPG, PNG, or PDF file.";
            }

            return null;
        }

        public async Task<(bool Success, string? ErrorMessage, IdVerification? Verification)> SubmitVerificationAsync(
            int userId,
            VerifyIdentityViewModel model,
            string storageRootPath)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            AppUser? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null)
            {
                return (false, "User account was not found.", null);
            }

            string? frontErr = ValidateFile(model.IdFront, "ID - front");
            if (frontErr != null) return (false, frontErr, null);

            string? backErr = ValidateFile(model.IdBack, "ID - back");
            if (backErr != null) return (false, backErr, null);

            string? selfieErr = ValidateFile(model.SelfieWithId, "Selfie holding your ID");
            if (selfieErr != null) return (false, selfieErr, null);

            bool hasPriorSubmission = await _db.IdVerifications.AnyAsync(v => v.UserId == userId);

            IDbContextTransaction? transaction = null;
            string userFolder = Path.Combine(storageRootPath, userId.ToString());
            var savedFiles = new List<string>();

            try
            {
                if (_db.Database.IsRelational())
                {
                    transaction = await _db.Database.BeginTransactionAsync();
                }

                Directory.CreateDirectory(userFolder);

                string frontPath = await SaveUploadedFileAsync(model.IdFront!, userFolder, "front", savedFiles);
                string backPath = await SaveUploadedFileAsync(model.IdBack!, userFolder, "back", savedFiles);
                string selfiePath = await SaveUploadedFileAsync(model.SelfieWithId!, userFolder, "selfie", savedFiles);

                DateTime nowUtc = DateTime.UtcNow;

                var verification = new IdVerification
                {
                    UserId = userId,
                    IdType = model.IdType.Trim(),
                    FrontFilePath = $"{userId}/{frontPath}",
                    BackFilePath = $"{userId}/{backPath}",
                    SelfieFilePath = $"{userId}/{selfiePath}",
                    Status = "Pending",
                    IsResubmitted = hasPriorSubmission,
                    SubmittedAt = nowUtc
                };

                _db.IdVerifications.Add(verification);

                List<int> adminIds = await _db.Users
                    .Where(u => u.Role == "Admin")
                    .Select(u => u.Id)
                    .ToListAsync();

                string shortName = AccommodationService.FormatPublicReviewerName(user.FullName);
                string notifTitle = hasPriorSubmission
                    ? $"{shortName} resubmitted an ID for verification"
                    : $"{shortName} submitted an ID for verification";

                foreach (int adminId in adminIds)
                {
                    _db.Notifications.Add(new UserNotification
                    {
                        UserId = adminId,
                        Category = "Requests",
                        IconType = "verified",
                        TimeGroup = "Today",
                        Title = notifTitle,
                        Body = $"{user.Role} · {model.IdType.Trim()} waiting in the queue.",
                        TimeLabel = DateTime.Now.ToString("h:mm tt"),
                        ActionLabel = "Review ID",
                        ActionUrl = "/Admin/VerificationQueue",
                        IsRead = false,
                        CreatedAt = nowUtc
                    });
                }

                await _db.SaveChangesAsync();

                if (transaction != null)
                {
                    await transaction.CommitAsync();
                }

                return (true, null, verification);
            }
            catch
            {
                if (transaction != null)
                {
                    await transaction.RollbackAsync();
                }

                foreach (string path in savedFiles)
                {
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                }

                throw;
            }
            finally
            {
                if (transaction != null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }

        private static async Task<string> SaveUploadedFileAsync(
            IFormFile file,
            string folder,
            string prefix,
            List<string> trackedFiles)
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            string fileName = $"{prefix}_{Guid.NewGuid():N}{ext}";
            string fullPath = Path.Combine(folder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            trackedFiles.Add(fullPath);
            return fileName;
        }
    }
}