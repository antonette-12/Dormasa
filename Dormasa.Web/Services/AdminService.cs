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

        public async Task<AdminListingsViewModel> GetAdminListingsAsync(
            string? status = "All",
            int? universityId = null,
            string? accommodationType = null,
            string? searchQuery = null,
            int page = 1,
            int pageSize = 6)
        {
            string normalizedStatus = NormalizeListingStatusFilter(status);
            string normalizedType = NormalizeAccommodationType(accommodationType);
            string trimmedSearch = searchQuery?.Trim() ?? string.Empty;
            int safePageSize = pageSize <= 0 ? 6 : pageSize;

            List<University> universities = await _db.Universities
                .OrderBy(u => u.Id)
                .ToListAsync();

            List<Accommodation> allListings = await _db.Accommodations
                .Include(a => a.University)
                .Include(a => a.Landlord)
                .ToListAsync();

            int totalAllCount = allListings.Count;
            int reportedCount = allListings.Count(a => a.IsReported);
            int activeCount = allListings.Count(a => !a.IsReported && a.ListingStatus == "Active");
            int fullCount = allListings.Count(a => !a.IsReported && a.ListingStatus == "Full");
            int draftCount = allListings.Count(a => !a.IsReported && a.ListingStatus == "Draft");
            int pausedCount = allListings.Count(a => !a.IsReported && a.ListingStatus == "Paused");

            IEnumerable<Accommodation> filtered = normalizedStatus switch
            {
                "Active" => allListings.Where(a => !a.IsReported && a.ListingStatus == "Active"),
                "Full" => allListings.Where(a => !a.IsReported && a.ListingStatus == "Full"),
                "Draft" => allListings.Where(a => !a.IsReported && a.ListingStatus == "Draft"),
                "Reported" => allListings.Where(a => a.IsReported),
                "Paused" => allListings.Where(a => !a.IsReported && a.ListingStatus == "Paused"),
                _ => allListings
            };

            if (universityId.HasValue && universityId.Value > 0)
            {
                filtered = filtered.Where(a => a.UniversityId == universityId.Value);
            }

            if (!string.IsNullOrEmpty(normalizedType))
            {
                filtered = filtered.Where(a => a.AccommodationType.Equals(normalizedType, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrEmpty(trimmedSearch))
            {
                filtered = filtered.Where(a =>
                    a.Title.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    a.Address.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    (a.Landlord != null && a.Landlord.FullName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)) ||
                    (a.University != null && (
                        a.University.ShortName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                        a.University.Name.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase))));
            }

            List<Accommodation> ordered = filtered
                .OrderBy(a => GetFeaturedListingOrder(a.Title))
                .ThenByDescending(a => a.IsReported)
                .ThenBy(a => a.Id)
                .ToList();

            int totalFiltered = ordered.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)safePageSize));
            int safePage = Math.Clamp(page, 1, totalPages);

            List<Accommodation> pagedSlice = ordered
                .Skip((safePage - 1) * safePageSize)
                .Take(safePageSize)
                .ToList();

            DateTime nowUtc = DateTime.UtcNow;

            List<AdminListingItemViewModel> mappedItems = pagedSlice.Select(a =>
            {
                string effectiveStatus = a.IsReported ? "Reported" : a.ListingStatus;
                string landlordFull = a.Landlord?.FullName ?? "Landlord";
                string landlordShort = landlordFull.EndsWith('.')
                    ? landlordFull
                    : AccommodationService.FormatPublicReviewerName(landlordFull);

                string? coverUrl = (a.PhotoUrlsCsv ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .FirstOrDefault(u => u.StartsWith('/') || u.StartsWith("http", StringComparison.OrdinalIgnoreCase));

                if (string.IsNullOrWhiteSpace(coverUrl) && !string.IsNullOrWhiteSpace(a.ImageUrl))
                {
                    coverUrl = a.ImageUrl;
                }

                string slotsLabel = a.ListingStatus == "Draft"
                    ? "Not set"
                    : $"{a.AvailableSlots} of {a.TotalSlots}";

                string ratingLabel = a.ReviewCount <= 0
                    ? "No reviews"
                    : $"{a.AverageRating:0.0} ({a.ReviewCount})";

                return new AdminListingItemViewModel
                {
                    Id = a.Id,
                    Title = a.Title,
                    AccommodationType = a.AccommodationType,
                    DormType = a.DormType,
                    CoverPhotoUrl = coverUrl,
                    LandlordShortName = landlordShort,
                    IsLandlordVerified = a.Landlord?.IsIdVerified ?? true,
                    UniversityShortName = a.University?.ShortName ?? "Campus",
                    MonthlyRent = a.MonthlyRent,
                    AvailableSlots = a.AvailableSlots,
                    TotalSlots = a.TotalSlots,
                    SlotsLabel = slotsLabel,
                    AverageRating = a.AverageRating,
                    ReviewCount = a.ReviewCount,
                    RatingLabel = ratingLabel,
                    EffectiveStatus = effectiveStatus,
                    IsReported = a.IsReported,
                    ReportReason = a.ReportReason,
                    ReportedByName = string.IsNullOrWhiteSpace(a.ReportedByName) ? "Verified student" : a.ReportedByName,
                    ReportedWhenLabel = a.ReportedAt.HasValue
                        ? FormatRelativeTime(a.ReportedAt.Value, nowUtc)
                        : "Recently"
                };
            }).ToList();

            int showingFrom = totalFiltered == 0 ? 0 : ((safePage - 1) * safePageSize) + 1;
            int showingTo = totalFiltered == 0 ? 0 : showingFrom + mappedItems.Count - 1;

            return new AdminListingsViewModel
            {
                TotalAllCount = totalAllCount,
                ActiveCount = activeCount,
                FullCount = fullCount,
                DraftCount = draftCount,
                ReportedCount = reportedCount,
                PausedCount = pausedCount,
                SelectedStatus = normalizedStatus,
                SelectedUniversityId = universityId,
                SelectedType = normalizedType,
                SearchQuery = trimmedSearch,
                Universities = universities,
                CurrentPage = safePage,
                PageSize = safePageSize,
                TotalFilteredCount = totalFiltered,
                TotalPages = totalPages,
                ShowingFrom = showingFrom,
                ShowingTo = showingTo,
                Items = mappedItems
            };
        }

        public async Task<(bool Success, string Message)> TogglePauseListingAsync(int accommodationId)
        {
            Accommodation? listing = await _db.Accommodations.FirstOrDefaultAsync(a => a.Id == accommodationId);
            if (listing == null)
            {
                return (false, "Listing not found.");
            }

            if (listing.ListingStatus == "Draft")
            {
                return (false, "Draft listings cannot be paused before they are published.");
            }

            if (listing.ListingStatus == "Paused")
            {
                listing.ListingStatus = listing.AvailableSlots > 0 ? "Active" : "Full";
                listing.IsActive = listing.AvailableSlots > 0;
                await _db.SaveChangesAsync();
                return (true, $"Resumed \"{listing.Title}\".");
            }

            listing.ListingStatus = "Paused";
            listing.IsActive = false;
            await _db.SaveChangesAsync();
            return (true, $"Paused \"{listing.Title}\" and hidden it from student search.");
        }

        public async Task<(bool Success, string Message)> ResolveListingReportAsync(int accommodationId, string decision)
        {
            Accommodation? listing = await _db.Accommodations.FirstOrDefaultAsync(a => a.Id == accommodationId);
            if (listing == null)
            {
                return (false, "Listing not found.");
            }

            bool shouldPause = string.Equals(decision, "Pause", StringComparison.OrdinalIgnoreCase);

            listing.IsReported = false;
            listing.ReportReason = null;
            listing.ReportedByName = null;
            listing.ReportedAt = null;

            if (shouldPause)
            {
                listing.ListingStatus = "Paused";
                listing.IsActive = false;
                await _db.SaveChangesAsync();
                return (true, $"Paused \"{listing.Title}\" following report review.");
            }

            await _db.SaveChangesAsync();
            return (true, $"Dismissed report on \"{listing.Title}\". Listing remains visible.");
        }

        public async Task<(bool Success, string Message)> FlagListingReportedAsync(int accommodationId, string? reason = null)
        {
            Accommodation? listing = await _db.Accommodations.FirstOrDefaultAsync(a => a.Id == accommodationId);
            if (listing == null)
            {
                return (false, "Listing not found.");
            }

            listing.IsReported = true;
            listing.ReportReason = string.IsNullOrWhiteSpace(reason)
                ? "Flagged by moderator for listing details and photo verification."
                : reason.Trim();
            listing.ReportedByName = "Admin review";
            listing.ReportedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            return (true, $"Flagged \"{listing.Title}\" under Reported.");
        }

        public async Task<(bool Success, string Message)> DeleteListingAsAdminAsync(int accommodationId)
        {
            Accommodation? listing = await _db.Accommodations.FirstOrDefaultAsync(a => a.Id == accommodationId);
            if (listing == null)
            {
                return (false, "Listing not found.");
            }

            string removedTitle = listing.Title;
            IDbContextTransaction? tx = null;

            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                List<Conversation> linkedConvs = await _db.Conversations
                    .Where(c => c.AccommodationId == accommodationId)
                    .ToListAsync();

                if (linkedConvs.Count > 0)
                {
                    List<int> convIds = linkedConvs.Select(c => c.Id).ToList();
                    List<ChatMessage> msgs = await _db.ChatMessages
                        .Where(m => convIds.Contains(m.ConversationId))
                        .ToListAsync();

                    if (msgs.Count > 0)
                    {
                        _db.ChatMessages.RemoveRange(msgs);
                    }

                    _db.Conversations.RemoveRange(linkedConvs);
                }

                List<RentalRequest> reqs = await _db.RentalRequests
                    .Where(r => r.AccommodationId == accommodationId)
                    .ToListAsync();

                if (reqs.Count > 0)
                {
                    _db.RentalRequests.RemoveRange(reqs);
                }

                _db.Accommodations.Remove(listing);
                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                return (true, $"Removed \"{removedTitle}\" from Dormasa.");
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

        public async Task<AdminReviewsViewModel> GetAdminReviewsAsync(
            string? status = "All",
            int? rating = null,
            string? searchQuery = null,
            int page = 1,
            int pageSize = 6)
        {
            string normalizedStatus = NormalizeReviewStatusFilter(status);
            int? validRating = rating.HasValue && rating.Value >= 1 && rating.Value <= 5 ? rating.Value : null;
            string trimmedSearch = searchQuery?.Trim() ?? string.Empty;
            int safePageSize = pageSize <= 0 ? 6 : pageSize;

            List<TenantReview> allReviews = await _db.TenantReviews
                .Include(r => r.Accommodation)
                .ToListAsync();

            DateTime nowUtc = DateTime.UtcNow;
            DateTime monthStartUtc = new DateTime(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            int totalReviewsCount = allReviews.Count;
            int reportedCount = allReviews.Count(r => r.ModerationStatus == "Reported");
            int totalRemovedCount = allReviews.Count(r => r.ModerationStatus == "Removed");
            int removedThisMonthCount = allReviews.Count(r =>
                r.ModerationStatus == "Removed" &&
                r.RemovedAt.HasValue &&
                r.RemovedAt.Value >= monthStartUtc);

            List<TenantReview> nonRemoved = allReviews
                .Where(r => r.ModerationStatus != "Removed")
                .ToList();

            decimal averageRating = nonRemoved.Count == 0
                ? 0m
                : Math.Round((decimal)nonRemoved.Average(r => r.Rating), 1, MidpointRounding.AwayFromZero);

            IEnumerable<TenantReview> filtered = normalizedStatus switch
            {
                "Reported" => allReviews.Where(r => r.ModerationStatus == "Reported"),
                "Removed" => allReviews.Where(r => r.ModerationStatus == "Removed"),
                _ => allReviews
            };

            if (validRating.HasValue)
            {
                filtered = filtered.Where(r => r.Rating == validRating.Value);
            }

            if (!string.IsNullOrEmpty(trimmedSearch))
            {
                filtered = filtered.Where(r =>
                    r.ReviewerName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    r.Comment.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase) ||
                    (r.Accommodation != null && r.Accommodation.Title.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(r.ReportSummary) && r.ReportSummary.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)));
            }

            List<TenantReview> ordered = filtered
                .OrderBy(r => GetFeaturedReviewOrder(r))
                .ThenBy(r => r.ModerationStatus == "Reported" ? 0 : (r.ModerationStatus == "Published" ? 1 : 2))
                .ThenByDescending(r => r.CreatedAt)
                .ToList();

            int totalFiltered = ordered.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)safePageSize));
            int safePage = Math.Clamp(page, 1, totalPages);

            List<TenantReview> pagedSlice = ordered
                .Skip((safePage - 1) * safePageSize)
                .Take(safePageSize)
                .ToList();

            List<AdminReviewItemViewModel> mappedItems = pagedSlice.Select(r => new AdminReviewItemViewModel
            {
                Id = r.Id,
                AccommodationId = r.AccommodationId,
                ListingTitle = r.Accommodation?.Title ?? "Listing",
                ReviewerName = r.ReviewerName,
                Initials = MessagingService.ComputeInitials(r.ReviewerName),
                StayPeriodLabel = r.StayPeriod,
                DateLabel = r.ReviewMonthLabel,
                Rating = r.Rating,
                Comment = r.Comment,
                ModerationStatus = r.ModerationStatus,
                ReportSummary = r.ReportSummary,
                RemovalReason = r.RemovalReason,
                RemovalNote = r.RemovalNote
            }).ToList();

            int showingFrom = totalFiltered == 0 ? 0 : ((safePage - 1) * safePageSize) + 1;
            int showingTo = totalFiltered == 0 ? 0 : showingFrom + mappedItems.Count - 1;

            return new AdminReviewsViewModel
            {
                TotalReviewsCount = totalReviewsCount,
                AverageRating = averageRating,
                ReportedCount = reportedCount,
                RemovedThisMonthCount = removedThisMonthCount,
                TotalRemovedCount = totalRemovedCount,
                SelectedStatus = normalizedStatus,
                SelectedRating = validRating,
                SearchQuery = trimmedSearch,
                CurrentPage = safePage,
                PageSize = safePageSize,
                TotalFilteredCount = totalFiltered,
                TotalPages = totalPages,
                ShowingFrom = showingFrom,
                ShowingTo = showingTo,
                Items = mappedItems
            };
        }

        public async Task<(bool Success, string Message)> KeepReviewAsync(int reviewId)
        {
            TenantReview? review = await _db.TenantReviews
                .Include(r => r.Accommodation)
                .FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
            {
                return (false, "Review not found.");
            }

            review.ModerationStatus = "Published";
            review.ReportSummary = null;
            await _db.SaveChangesAsync();

            return (true, $"Kept {review.ReviewerName}'s review published on {review.Accommodation?.Title ?? "listing"}.");
        }

        public async Task<(bool Success, string Message)> RemoveReviewAsync(
            int reviewId,
            string? reason,
            string? note = null)
        {
            string cleanReason = reason?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(cleanReason))
            {
                return (false, "Please choose a reason for removing this review.");
            }

            TenantReview? review = await _db.TenantReviews
                .Include(r => r.Accommodation)
                .FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
            {
                return (false, "Review not found.");
            }

            if (review.ModerationStatus == "Removed")
            {
                return (false, "This review has already been removed.");
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                review.ModerationStatus = "Removed";
                review.ReportSummary = null;
                review.RemovalReason = cleanReason.Length > 200 ? cleanReason[..200] : cleanReason;
                string cleanNote = note?.Trim() ?? string.Empty;
                review.RemovalNote = string.IsNullOrEmpty(cleanNote)
                    ? null
                    : (cleanNote.Length > 400 ? cleanNote[..400] : cleanNote);
                review.RemovedAt = DateTime.UtcNow;

                if (review.Accommodation != null)
                {
                    Accommodation listing = review.Accommodation;
                    List<TenantReview> remainingDbReviews = await _db.TenantReviews
                        .Where(r => r.AccommodationId == listing.Id && r.Id != review.Id && r.ModerationStatus != "Removed")
                        .ToListAsync();

                    int updatedCount = Math.Max(0, listing.ReviewCount - 1);
                    listing.ReviewCount = updatedCount;

                    if (updatedCount == 0)
                    {
                        listing.AverageRating = 0m;
                    }
                    else if (remainingDbReviews.Count == updatedCount && remainingDbReviews.Count > 0)
                    {
                        listing.AverageRating = Math.Round(
                            (decimal)remainingDbReviews.Average(r => r.Rating),
                            1,
                            MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        decimal prevTotal = listing.AverageRating * (updatedCount + 1);
                        decimal newTotal = Math.Max(updatedCount, prevTotal - review.Rating);
                        listing.AverageRating = Math.Clamp(
                            Math.Round(newTotal / updatedCount, 1, MidpointRounding.AwayFromZero),
                            1.0m,
                            5.0m);
                    }
                }

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                string listingTitle = review.Accommodation?.Title ?? "the listing";
                return (true, $"Removed {review.ReviewerName}'s review from {listingTitle} and updated the average rating.");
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

        public async Task<(bool Success, string Message)> RestoreReviewAsync(int reviewId)
        {
            TenantReview? review = await _db.TenantReviews
                .Include(r => r.Accommodation)
                .FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
            {
                return (false, "Review not found.");
            }

            if (review.ModerationStatus != "Removed")
            {
                return (false, "Only removed reviews can be restored.");
            }

            IDbContextTransaction? tx = null;
            try
            {
                if (_db.Database.IsRelational())
                {
                    tx = await _db.Database.BeginTransactionAsync();
                }

                review.ModerationStatus = "Published";
                review.RemovalReason = null;
                review.RemovalNote = null;
                review.RemovedAt = null;

                if (review.Accommodation != null)
                {
                    Accommodation listing = review.Accommodation;
                    List<TenantReview> activeDbReviews = await _db.TenantReviews
                        .Where(r => r.AccommodationId == listing.Id && (r.Id == review.Id || r.ModerationStatus != "Removed"))
                        .ToListAsync();

                    int updatedCount = listing.ReviewCount + 1;
                    listing.ReviewCount = updatedCount;

                    if (activeDbReviews.Count == updatedCount && activeDbReviews.Count > 0)
                    {
                        listing.AverageRating = Math.Round(
                            (decimal)activeDbReviews.Average(r => r.Rating),
                            1,
                            MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        decimal newTotal = (listing.AverageRating * (updatedCount - 1)) + review.Rating;
                        listing.AverageRating = Math.Clamp(
                            Math.Round(newTotal / updatedCount, 1, MidpointRounding.AwayFromZero),
                            1.0m,
                            5.0m);
                    }
                }

                await _db.SaveChangesAsync();

                if (tx != null)
                {
                    await tx.CommitAsync();
                }

                string listingTitle = review.Accommodation?.Title ?? "the listing";
                return (true, $"Restored {review.ReviewerName}'s review on {listingTitle} and updated the average rating.");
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

        public async Task<(bool Success, string Message)> FlagReviewReportedAsync(int reviewId, string? summary = null)
        {
            TenantReview? review = await _db.TenantReviews
                .Include(r => r.Accommodation)
                .FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
            {
                return (false, "Review not found.");
            }

            review.ModerationStatus = "Reported";
            review.ReportSummary = string.IsNullOrWhiteSpace(summary)
                ? "Reported for admin review: check compliance with Dormasa review rules."
                : summary.Trim();

            await _db.SaveChangesAsync();
            return (true, $"Flagged {review.ReviewerName}'s review under Reported.");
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

        private static int GetFeaturedReviewOrder(TenantReview r)
        {
            string title = r.Accommodation?.Title ?? string.Empty;

            if (r.ReviewerName == "Carla D." && title == "Rizal Bedspace")
            {
                return 1;
            }

            if (r.ReviewerName == "Bea S." && title == "Luna Residences")
            {
                return 2;
            }

            if (r.ReviewerName == "Maria S." && title == "Sampaguita Dorm")
            {
                return 3;
            }

            if (r.ReviewerName == "Ken A." && title == "Mabini Bedspaces")
            {
                return 4;
            }

            return 100;
        }

        private static string NormalizeReviewStatusFilter(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                return "All";
            }

            string trimmed = status.Trim();
            if (trimmed.Equals("Reported", StringComparison.OrdinalIgnoreCase)) return "Reported";
            if (trimmed.Equals("Removed", StringComparison.OrdinalIgnoreCase)) return "Removed";
            return "All";
        }

        private static int GetFeaturedListingOrder(string title)
        {
            return title switch
            {
                "Sampaguita Dorm" => 1,
                "Sampaguita Annex" => 2,
                "Narra Studio" => 3,
                "Luna Residences" => 4,
                "Rizal Bedspace" => 5,
                "Mabini Bedspaces" => 6,
                _ => 100
            };
        }

        private static string NormalizeListingStatusFilter(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                return "All";
            }

            string trimmed = status.Trim();
            if (trimmed.Equals("Active", StringComparison.OrdinalIgnoreCase)) return "Active";
            if (trimmed.Equals("Full", StringComparison.OrdinalIgnoreCase)) return "Full";
            if (trimmed.Equals("Draft", StringComparison.OrdinalIgnoreCase)) return "Draft";
            if (trimmed.Equals("Reported", StringComparison.OrdinalIgnoreCase)) return "Reported";
            if (trimmed.Equals("Paused", StringComparison.OrdinalIgnoreCase)) return "Paused";
            return "All";
        }

        private static string NormalizeAccommodationType(string? type)
        {
            if (string.IsNullOrWhiteSpace(type))
            {
                return string.Empty;
            }

            string trimmed = type.Trim();
            if (trimmed.Equals("Dorm", StringComparison.OrdinalIgnoreCase)) return "Dorm";
            if (trimmed.Equals("Apartment", StringComparison.OrdinalIgnoreCase)) return "Apartment";
            if (trimmed.Equals("Bedspace", StringComparison.OrdinalIgnoreCase)) return "Bedspace";
            if (trimmed.Equals("Condo unit", StringComparison.OrdinalIgnoreCase)) return "Condo unit";
            return string.Empty;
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