using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Web.Services
{
    public class AccommodationService : IAccommodationService
    {
        private readonly ApplicationDbContext _db;

        public AccommodationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<BrowseViewModel> GetBrowseDataAsync(BrowseViewModel filter, int? currentUserId = null)
        {
            filter ??= new BrowseViewModel();

            List<University> universities = await _db.Universities
                .OrderBy(u => u.Id)
                .ToListAsync();

            if (filter.UniversityId == null && string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                University? defaultCampus = universities.FirstOrDefault(u => u.ShortName == "PUP Sta. Mesa")
                    ?? universities.FirstOrDefault();

                if (defaultCampus != null)
                {
                    filter.UniversityId = defaultCampus.Id;
                }
            }

            IQueryable<Accommodation> query = _db.Accommodations
                .Include(a => a.University)
                .Include(a => a.Landlord)
                .Where(a => a.IsActive);

            if (filter.UniversityId.HasValue && filter.UniversityId.Value > 0)
            {
                query = query.Where(a => a.UniversityId == filter.UniversityId.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                string term = filter.SearchQuery.Trim().ToLower();
                query = query.Where(a =>
                    a.Title.ToLower().Contains(term) ||
                    a.Address.ToLower().Contains(term) ||
                    (a.University != null && (
                        a.University.ShortName.ToLower().Contains(term) ||
                        a.University.Name.ToLower().Contains(term) ||
                        a.University.Area.ToLower().Contains(term))));
            }

            List<string> selectedTypes = filter.Types.Where(t => !string.IsNullOrWhiteSpace(t)).ToList();
            if (selectedTypes.Count > 0)
            {
                query = query.Where(a => selectedTypes.Contains(a.AccommodationType));
            }

            List<string> selectedDormTypes = filter.DormTypes.Where(d => !string.IsNullOrWhiteSpace(d)).ToList();
            if (selectedDormTypes.Count > 0)
            {
                query = query.Where(a => selectedDormTypes.Contains(a.DormType));
            }

            List<string> selectedRoomTypes = filter.RoomTypes.Where(r => !string.IsNullOrWhiteSpace(r)).ToList();
            if (selectedRoomTypes.Count > 0)
            {
                query = query.Where(a => selectedRoomTypes.Contains(a.RoomType));
            }

            if (filter.MinBudget.HasValue && filter.MinBudget.Value > 0)
            {
                query = query.Where(a => a.MonthlyRent >= filter.MinBudget.Value);
            }

            if (filter.MaxBudget.HasValue && filter.MaxBudget.Value > 0)
            {
                query = query.Where(a => a.MonthlyRent <= filter.MaxBudget.Value);
            }

            if (filter.MinRating.HasValue && filter.MinRating.Value > 0)
            {
                query = query.Where(a => a.AverageRating >= filter.MinRating.Value);
            }

            query = filter.SortBy switch
            {
                "PriceAsc" => query.OrderBy(a => a.MonthlyRent).ThenBy(a => a.Id),
                "PriceDesc" => query.OrderByDescending(a => a.MonthlyRent).ThenBy(a => a.Id),
                "RatingDesc" => query.OrderByDescending(a => a.AverageRating).ThenByDescending(a => a.ReviewCount),
                "Nearest" => query.OrderBy(a => a.DistanceMeters).ThenBy(a => a.Id),
                _ => query.OrderBy(a => a.Id)
            };

            List<Accommodation> results = await query.ToListAsync();

            var savedIds = new HashSet<int>();
            if (currentUserId.HasValue)
            {
                List<int> ids = await _db.SavedListings
                    .Where(s => s.UserId == currentUserId.Value)
                    .Select(s => s.AccommodationId)
                    .ToListAsync();
                savedIds = ids.ToHashSet();
            }

            string campusLabel = "all campuses";
            if (filter.UniversityId.HasValue && filter.UniversityId.Value > 0)
            {
                campusLabel = universities.FirstOrDefault(u => u.Id == filter.UniversityId.Value)?.ShortName ?? "campus";
            }
            else if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
            {
                campusLabel = filter.SearchQuery.Trim();
            }

            filter.Universities = universities;
            filter.Listings = results;
            filter.SavedAccommodationIds = savedIds;
            filter.ActiveCampusName = campusLabel;

            return filter;
        }

        public async Task<bool> ToggleSaveAsync(int userId, int accommodationId)
        {
            SavedListing? existing = await _db.SavedListings
                .FirstOrDefaultAsync(s => s.UserId == userId && s.AccommodationId == accommodationId);

            if (existing != null)
            {
                _db.SavedListings.Remove(existing);
                await _db.SaveChangesAsync();
                return false;
            }

            bool listingExists = await _db.Accommodations.AnyAsync(a => a.Id == accommodationId);
            if (!listingExists)
            {
                return false;
            }

            _db.SavedListings.Add(new SavedListing
            {
                UserId = userId,
                AccommodationId = accommodationId,
                SavedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            return true;
        }
    }
}