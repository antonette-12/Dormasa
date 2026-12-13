using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Web.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(ApplicationDbContext db, IAuthService authService)
        {
            await db.Database.MigrateAsync();

            if (!await db.Users.AnyAsync())
            {
                var demoUsers = new List<AppUser>
                {
                    new AppUser
                    {
                        FullName = "Juan Dela Cruz",
                        Email = "student@school.edu",
                        MobileNumber = "0917 100 2000",
                        PasswordHash = authService.HashPassword("Dormasa@123"),
                        Role = "Student",
                        IsIdVerified = true,
                        AccountStatus = "Active"
                    },
                    new AppUser
                    {
                        FullName = "Maria Santos",
                        Email = "landlord@dormasa.ph",
                        MobileNumber = "0917 300 4000",
                        PasswordHash = authService.HashPassword("Dormasa@123"),
                        Role = "Landlord",
                        IsIdVerified = true,
                        AccountStatus = "Active"
                    }
                };

                db.Users.AddRange(demoUsers);
                await db.SaveChangesAsync();
            }

            if (await db.Universities.AnyAsync())
            {
                return;
            }

            AppUser? landlord = await db.Users
                .FirstOrDefaultAsync(u => u.Role == "Landlord")
                ?? await db.Users.FirstAsync();

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines - Sta. Mesa",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            var ust = new University
            {
                Name = "University of Santo Tomas",
                ShortName = "UST España",
                Area = "Sampaloc, Manila"
            };

            var upd = new University
            {
                Name = "University of the Philippines Diliman",
                ShortName = "UP Diliman",
                Area = "Diliman, Quezon City"
            };

            db.Universities.AddRange(pup, ust, upd);
            await db.SaveChangesAsync();

            var listings = new List<Accommodation>
            {
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Mabini Bedspaces",
                    AccommodationType = "Bedspace",
                    DormType = "Male-only",
                    RoomType = "Shared",
                    MonthlyRent = 2800m,
                    DistanceMeters = 400,
                    Address = "Mabini St., Sta. Mesa, Manila",
                    Description = "Budget-friendly shared bedspace with study desks, Wi-Fi, and 24/7 CCTV near PUP Main Gate.",
                    AverageRating = 4.6m,
                    ReviewCount = 38,
                    IsTopRated = true,
                    AvailableSlots = 4
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Sampaguita Dorm",
                    AccommodationType = "Dorm",
                    DormType = "Female-only",
                    RoomType = "Shared",
                    MonthlyRent = 4500m,
                    DistanceMeters = 250,
                    Address = "Teresa St., Sta. Mesa, Manila",
                    Description = "Clean, secure female dormitory just a 3-minute walk from PUP Sta. Mesa with biometric entry.",
                    AverageRating = 4.8m,
                    ReviewCount = 52,
                    IsTopRated = true,
                    AvailableSlots = 3
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Narra Apartments",
                    AccommodationType = "Apartment",
                    DormType = "Co-ed",
                    RoomType = "Private",
                    MonthlyRent = 8000m,
                    DistanceMeters = 600,
                    Address = "Pureza St., Sta. Mesa, Manila",
                    Description = "Private studio apartment near LRT-2 Pureza and PUP with own bathroom and kitchenette.",
                    AverageRating = 4.4m,
                    ReviewCount = 19,
                    IsTopRated = false,
                    AvailableSlots = 2
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Kalayaan Dorm",
                    AccommodationType = "Dorm",
                    DormType = "Co-ed",
                    RoomType = "Shared",
                    MonthlyRent = 3900m,
                    DistanceMeters = 900,
                    Address = "Altura St., Sta. Mesa, Manila",
                    Description = "Spacious co-ed student dormitory with common study lounge and laundry area.",
                    AverageRating = 4.1m,
                    ReviewCount = 7,
                    IsTopRated = false,
                    AvailableSlots = 5
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Luna Residences",
                    AccommodationType = "Apartment",
                    DormType = "Co-ed",
                    RoomType = "Private",
                    MonthlyRent = 6500m,
                    DistanceMeters = 750,
                    Address = "V. Mapa St., Sta. Mesa, Manila",
                    Description = "Quiet private room apartment with air-conditioning, fiber internet, and sub-metered utilities.",
                    AverageRating = 4.7m,
                    ReviewCount = 24,
                    IsTopRated = false,
                    AvailableSlots = 2
                },
                new Accommodation
                {
                    UniversityId = pup.Id,
                    LandlordId = landlord.Id,
                    Title = "Rizal Bedspace",
                    AccommodationType = "Bedspace",
                    DormType = "Female-only",
                    RoomType = "Shared",
                    MonthlyRent = 3200m,
                    DistanceMeters = 1100,
                    Address = "Old Sta. Mesa, Manila",
                    Description = "Affordable female bedspace with individual lockers, drinking water included, and curfew security.",
                    AverageRating = 3.9m,
                    ReviewCount = 11,
                    IsTopRated = false,
                    AvailableSlots = 6
                },
                new Accommodation
                {
                    UniversityId = ust.Id,
                    LandlordId = landlord.Id,
                    Title = "Dapitan Student Suites",
                    AccommodationType = "Dorm",
                    DormType = "Co-ed",
                    RoomType = "Shared",
                    MonthlyRent = 5500m,
                    DistanceMeters = 180,
                    Address = "Dapitan St., Sampaloc, Manila",
                    Description = "Modern student dorm steps away from UST Dapitan Gate with study pods and Wi-Fi.",
                    AverageRating = 4.7m,
                    ReviewCount = 41,
                    IsTopRated = true,
                    AvailableSlots = 3
                },
                new Accommodation
                {
                    UniversityId = upd.Id,
                    LandlordId = landlord.Id,
                    Title = "Katipunan Study Loft",
                    AccommodationType = "Apartment",
                    DormType = "Co-ed",
                    RoomType = "Private",
                    MonthlyRent = 7800m,
                    DistanceMeters = 500,
                    Address = "Katipunan Ave., Quezon City",
                    Description = "Bright private studio near UP Diliman with high-speed fiber internet and 24-hour guard.",
                    AverageRating = 4.6m,
                    ReviewCount = 29,
                    IsTopRated = true,
                    AvailableSlots = 2
                }
            };

            db.Accommodations.AddRange(listings);
            await db.SaveChangesAsync();
        }
    }
}