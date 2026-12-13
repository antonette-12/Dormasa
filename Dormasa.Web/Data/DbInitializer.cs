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

            if (!await db.Universities.AnyAsync())
            {
                AppUser landlord = await db.Users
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

            if (!await db.Conversations.AnyAsync())
            {
                AppUser? student = await db.Users.FirstOrDefaultAsync(u => u.Email == "student@school.edu")
                    ?? await db.Users.FirstOrDefaultAsync(u => u.Role == "Student");

                if (student == null)
                {
                    return;
                }

                string defaultHash = authService.HashPassword("Dormasa@123");

                AppUser ana = await EnsureLandlordAsync(db, "Ana R.", "ana.r@dormasa.ph", defaultHash);
                AppUser rey = await EnsureLandlordAsync(db, "Rey T.", "rey.t@dormasa.ph", defaultHash);
                AppUser liza = await EnsureLandlordAsync(db, "Liza M.", "liza.m@dormasa.ph", defaultHash);

                Accommodation? sampaguita = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Sampaguita Dorm");
                Accommodation? mabini = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Mabini Bedspaces");
                Accommodation? luna = await db.Accommodations.FirstOrDefaultAsync(a => a.Title == "Luna Residences");

                if (sampaguita == null || mabini == null || luna == null)
                {
                    return;
                }

                sampaguita.LandlordId = ana.Id;
                mabini.LandlordId = rey.Id;
                luna.LandlordId = liza.Id;
                await db.SaveChangesAsync();

                DateTime now = DateTime.UtcNow;

                var threadAna = new Conversation
                {
                    StudentId = student.Id,
                    LandlordId = ana.Id,
                    AccommodationId = sampaguita.Id,
                    LastMessageAt = now.AddMinutes(-5)
                };

                var threadRey = new Conversation
                {
                    StudentId = student.Id,
                    LandlordId = rey.Id,
                    AccommodationId = mabini.Id,
                    LastMessageAt = now.AddDays(-1)
                };

                var threadLiza = new Conversation
                {
                    StudentId = student.Id,
                    LandlordId = liza.Id,
                    AccommodationId = luna.Id,
                    LastMessageAt = now.AddDays(-3)
                };

                db.Conversations.AddRange(threadAna, threadRey, threadLiza);
                await db.SaveChangesAsync();

                db.ChatMessages.AddRange(
                    new ChatMessage
                    {
                        ConversationId = threadAna.Id,
                        SenderId = ana.Id,
                        Content = "Hi Juan! Thanks for your interest in Sampaguita Dorm.",
                        DisplayTimeLabel = "10:12 AM",
                        IsRead = true,
                        SentAt = now.AddMinutes(-17)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadAna.Id,
                        SenderId = student.Id,
                        Content = "Hello! Is there still a slot for next semester?",
                        DisplayTimeLabel = "10:15 AM",
                        IsRead = true,
                        SentAt = now.AddMinutes(-14)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadAna.Id,
                        SenderId = ana.Id,
                        Content = "Yes, 3 slots are left in the shared rooms. Would you like to visit this weekend?",
                        DisplayTimeLabel = "10:20 AM",
                        IsRead = false,
                        SentAt = now.AddMinutes(-9)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadAna.Id,
                        SenderId = student.Id,
                        Content = "Yes please. Saturday afternoon works for me.",
                        DisplayTimeLabel = "10:22 AM",
                        IsRead = true,
                        SentAt = now.AddMinutes(-7)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadAna.Id,
                        SenderId = ana.Id,
                        Content = "Great, Saturday at 2 PM. Please bring a valid ID.",
                        DisplayTimeLabel = "10:24 AM",
                        IsRead = false,
                        SentAt = now.AddMinutes(-5)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadRey.Id,
                        SenderId = student.Id,
                        Content = "Hi Sir Rey! Do you still have bedspace slots near PUP?",
                        DisplayTimeLabel = "Yesterday",
                        IsRead = true,
                        SentAt = now.AddDays(-1).AddMinutes(-20)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadRey.Id,
                        SenderId = rey.Id,
                        Content = "The male-only room still has one slot open.",
                        DisplayTimeLabel = "Yesterday",
                        IsRead = true,
                        SentAt = now.AddDays(-1)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadLiza.Id,
                        SenderId = student.Id,
                        Content = "Good day! How much is the monthly rent for the private room?",
                        DisplayTimeLabel = "Mon",
                        IsRead = true,
                        SentAt = now.AddDays(-3).AddMinutes(-15)
                    },
                    new ChatMessage
                    {
                        ConversationId = threadLiza.Id,
                        SenderId = liza.Id,
                        Content = "Thanks for asking! The private room is ₱6,500.",
                        DisplayTimeLabel = "Mon",
                        IsRead = true,
                        SentAt = now.AddDays(-3)
                    });

                await db.SaveChangesAsync();
            }
        }

        private static async Task<AppUser> EnsureLandlordAsync(
            ApplicationDbContext db,
            string fullName,
            string email,
            string passwordHash)
        {
            AppUser? existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (existing != null)
            {
                return existing;
            }

            var landlord = new AppUser
            {
                FullName = fullName,
                Email = email,
                PasswordHash = passwordHash,
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            db.Users.Add(landlord);
            await db.SaveChangesAsync();
            return landlord;
        }
    }
}