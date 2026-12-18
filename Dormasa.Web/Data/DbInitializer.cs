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

            University pup = await EnsureUniversityAsync(
                db,
                "Polytechnic University of the Philippines - Sta. Mesa",
                "PUP Sta. Mesa",
                "Sta. Mesa, Manila",
                14.5979,
                121.0108);

            await EnsureUniversityAsync(
                db,
                "University of Santo Tomas",
                "UST España",
                "Sampaloc, Manila",
                14.6098,
                120.9896);

            await EnsureUniversityAsync(
                db,
                "University of the Philippines Diliman",
                "UP Diliman",
                "Diliman, Quezon City",
                14.6537,
                121.0685);

            string defaultPasswordHash = authService.HashPassword("Dormasa@123");
            DateTime now = DateTime.UtcNow;

            AppUser admin = await EnsureAccountExistsAsync(
                db,
                fullName: "Admin Dormasa",
                email: "admin@dormasa.ph",
                mobileNumber: "0917 000 0001",
                passwordHash: defaultPasswordHash,
                role: "Admin",
                preferredUniversityId: null,
                idTypeForVerification: null,
                joinedAtUtc: now.AddDays(-15));

            AppUser keptStudent = await EnsureAccountExistsAsync(
                db,
                fullName: "Antonette Reyes",
                email: "reyesantonette556@gmail.com",
                mobileNumber: "0917 301 1001",
                passwordHash: defaultPasswordHash,
                role: "Student",
                preferredUniversityId: pup.Id,
                idTypeForVerification: "PhilSys National ID",
                joinedAtUtc: now.AddDays(-15));

            AppUser keptLandlord = await EnsureAccountExistsAsync(
                db,
                fullName: "Maria Christina Reyes",
                email: "mariachristinareyes8@gmail.com",
                mobileNumber: "0917 302 2002",
                passwordHash: defaultPasswordHash,
                role: "Landlord",
                preferredUniversityId: null,
                idTypeForVerification: "Driver's license",
                joinedAtUtc: now.AddDays(-15));

            AppUser magtanggol = await EnsureAccountExistsAsync(
                db,
                fullName: "Magtanggol Gatdula",
                email: "magtanggol.gatdula@gmail.com",
                mobileNumber: "0917 410 1101",
                passwordHash: defaultPasswordHash,
                role: "Landlord",
                preferredUniversityId: null,
                idTypeForVerification: "PhilSys National ID",
                joinedAtUtc: now.AddDays(-14));

            AppUser dominador = await EnsureAccountExistsAsync(
                db,
                fullName: "Dominador Dimagiba",
                email: "dominador.dimagiba@gmail.com",
                mobileNumber: "0918 520 2202",
                passwordHash: defaultPasswordHash,
                role: "Landlord",
                preferredUniversityId: null,
                idTypeForVerification: "Driver's license",
                joinedAtUtc: now.AddDays(-12));

            AppUser lucio = await EnsureAccountExistsAsync(
                db,
                fullName: "Lucio Margallo",
                email: "lucio.margallo@gmail.com",
                mobileNumber: "0919 630 3303",
                passwordHash: defaultPasswordHash,
                role: "Landlord",
                preferredUniversityId: null,
                idTypeForVerification: "Passport",
                joinedAtUtc: now.AddDays(-10));

            AppUser nashty = await EnsureAccountExistsAsync(
                db,
                fullName: "Nashty Ann",
                email: "nashty.ann@gmail.com",
                mobileNumber: "0920 740 4404",
                passwordHash: defaultPasswordHash,
                role: "Landlord",
                preferredUniversityId: null,
                idTypeForVerification: "UMID",
                joinedAtUtc: now.AddDays(-8));

            AppUser jhunalyn = await EnsureAccountExistsAsync(
                db,
                fullName: "Jhunalyn Batumbakal",
                email: "jhunalyn.batumbakal@gmail.com",
                mobileNumber: "0921 850 5505",
                passwordHash: defaultPasswordHash,
                role: "Landlord",
                preferredUniversityId: null,
                idTypeForVerification: "Driver's license",
                joinedAtUtc: now.AddDays(-6));

            AppUser kyuzhel = await EnsureAccountExistsAsync(
                db,
                fullName: "Kyuzhel Manginday",
                email: "kyuzhel.manginday@gmail.com",
                mobileNumber: "0917 910 6601",
                passwordHash: defaultPasswordHash,
                role: "Student",
                preferredUniversityId: pup.Id,
                idTypeForVerification: "PhilSys National ID",
                joinedAtUtc: now.AddDays(-11));

            AppUser malou = await EnsureAccountExistsAsync(
                db,
                fullName: "Malou Wang",
                email: "malou.wang@gmail.com",
                mobileNumber: "0918 920 6602",
                passwordHash: defaultPasswordHash,
                role: "Student",
                preferredUniversityId: pup.Id,
                idTypeForVerification: "Passport",
                joinedAtUtc: now.AddDays(-9));

            AppUser keanu = await EnsureAccountExistsAsync(
                db,
                fullName: "Keanu Reeves",
                email: "keanu.reeves@gmail.com",
                mobileNumber: "0919 930 6603",
                passwordHash: defaultPasswordHash,
                role: "Student",
                preferredUniversityId: pup.Id,
                idTypeForVerification: "Driver's license",
                joinedAtUtc: now.AddDays(-7));

            AppUser haytham = await EnsureAccountExistsAsync(
                db,
                fullName: "Haytham Ezio",
                email: "haytham.ezio@gmail.com",
                mobileNumber: "0920 940 6604",
                passwordHash: defaultPasswordHash,
                role: "Student",
                preferredUniversityId: pup.Id,
                idTypeForVerification: "PhilSys National ID",
                joinedAtUtc: now.AddDays(-5));

            AppUser fretty = await EnsureAccountExistsAsync(
                db,
                fullName: "Fretty Mae Domingo",
                email: "frettymae.domingo@gmail.com",
                mobileNumber: "0921 950 6605",
                passwordHash: defaultPasswordHash,
                role: "Student",
                preferredUniversityId: pup.Id,
                idTypeForVerification: "Postal ID",
                joinedAtUtc: now.AddDays(-4));

            if (!await db.Notifications.AnyAsync())
            {
                AppUser[] landlords = { keptLandlord, magtanggol, dominador, lucio, nashty, jhunalyn };
                foreach (AppUser host in landlords)
                {
                    db.Notifications.Add(new UserNotification
                    {
                        UserId = host.Id,
                        Category = "System",
                        IconType = "verified",
                        TimeGroup = "Earlier",
                        Title = "Your landlord account is verified",
                        Body = "Your Verified landlord badge is active on all published listings.",
                        TimeLabel = "Verified",
                        ActionUrl = "/Settings#section-verification",
                        IsRead = true,
                        CreatedAt = now.AddDays(-5)
                    });
                }

                AppUser[] students = { keptStudent, kyuzhel, malou, keanu, haytham, fretty };
                foreach (AppUser stu in students)
                {
                    db.Notifications.Add(new UserNotification
                    {
                        UserId = stu.Id,
                        Category = "System",
                        IconType = "verified",
                        TimeGroup = "Earlier",
                        Title = "Your account is verified",
                        Body = "You can now rent, message and review.",
                        TimeLabel = "Verified",
                        ActionUrl = "/Settings#section-verification",
                        IsRead = true,
                        CreatedAt = now.AddDays(-4)
                    });
                }

                db.Notifications.AddRange(
                    new UserNotification
                    {
                        UserId = admin.Id,
                        Category = "System",
                        IconType = "verified",
                        TimeGroup = "Today",
                        Title = "6 landlord accounts are verified and active",
                        Body = $"{keptLandlord.FullName}, Magtanggol Gatdula, Dominador Dimagiba, Lucio Margallo, Nashty Ann, and Jhunalyn Batumbakal.",
                        TimeLabel = "Today",
                        ActionLabel = "View landlords",
                        ActionUrl = "/Admin/Users?tab=Landlords",
                        IsRead = false,
                        CreatedAt = now.AddHours(-1)
                    },
                    new UserNotification
                    {
                        UserId = admin.Id,
                        Category = "System",
                        IconType = "verified",
                        TimeGroup = "Today",
                        Title = "6 student accounts are verified and active",
                        Body = $"{keptStudent.FullName}, Kyuzhel Manginday, Malou Wang, Keanu Reeves, Haytham Ezio, and Fretty Mae Domingo.",
                        TimeLabel = "Today",
                        ActionLabel = "View students",
                        ActionUrl = "/Admin/Users?tab=Students",
                        IsRead = false,
                        CreatedAt = now.AddHours(-2)
                    });

                await db.SaveChangesAsync();
            }
        }

        private static async Task<University> EnsureUniversityAsync(
            ApplicationDbContext db,
            string name,
            string shortName,
            string area,
            double latitude,
            double longitude)
        {
            University? existing = await db.Universities
                .FirstOrDefaultAsync(u => u.ShortName == shortName);

            if (existing != null)
            {
                if (Math.Abs(existing.Latitude - latitude) > 0.0001 || Math.Abs(existing.Longitude - longitude) > 0.0001)
                {
                    existing.Latitude = latitude;
                    existing.Longitude = longitude;
                    await db.SaveChangesAsync();
                }
                return existing;
            }

            var uni = new University
            {
                Name = name,
                ShortName = shortName,
                Area = area,
                Latitude = latitude,
                Longitude = longitude
            };

            db.Universities.Add(uni);
            await db.SaveChangesAsync();
            return uni;
        }

        private static async Task<AppUser> EnsureAccountExistsAsync(
            ApplicationDbContext db,
            string fullName,
            string email,
            string mobileNumber,
            string passwordHash,
            string role,
            int? preferredUniversityId,
            string? idTypeForVerification,
            DateTime joinedAtUtc)
        {
            string normalizedEmail = email.Trim().ToLowerInvariant();
            AppUser? existing = await db.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);

            if (existing == null)
            {
                existing = new AppUser
                {
                    FullName = fullName,
                    Email = normalizedEmail,
                    MobileNumber = mobileNumber,
                    PasswordHash = passwordHash,
                    Role = role,
                    PreferredUniversityId = preferredUniversityId,
                    IsIdVerified = true,
                    AccountStatus = "Active",
                    NotifyNewMessages = true,
                    NotifyRentalUpdates = true,
                    CreatedAt = joinedAtUtc
                };

                db.Users.Add(existing);
                await db.SaveChangesAsync();
            }

            if (!string.IsNullOrWhiteSpace(idTypeForVerification))
            {
                bool hasAnyVerification = await db.IdVerifications
                    .AnyAsync(v => v.UserId == existing.Id);

                if (!hasAnyVerification)
                {
                    string slug = existing.Email.Split('@')[0].Replace('.', '-');

                    db.IdVerifications.Add(new IdVerification
                    {
                        UserId = existing.Id,
                        IdType = idTypeForVerification,
                        FrontFilePath = $"verified/{slug}-front.jpg",
                        BackFilePath = $"verified/{slug}-back.jpg",
                        SelfieFilePath = $"verified/{slug}-selfie.jpg",
                        Status = "Approved",
                        IsResubmitted = false,
                        SubmittedAt = joinedAtUtc.AddMinutes(20),
                        ReviewedAt = joinedAtUtc.AddHours(2)
                    });

                    await db.SaveChangesAsync();
                }
            }

            return existing;
        }
    }
}
