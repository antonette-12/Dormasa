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

            if (await db.Users.AnyAsync())
            {
                return;
            }

            var demoUsers = new List<AppUser>
            {
                new AppUser
                {
                    FullName = "Juan Dela Cruz",
                    Email = "student@school.edu",
                    PasswordHash = authService.HashPassword("Dormasa@123"),
                    Role = "Student",
                    IsIdVerified = true,
                    AccountStatus = "Active"
                },
                new AppUser
                {
                    FullName = "Maria Santos",
                    Email = "landlord@dormasa.ph",
                    PasswordHash = authService.HashPassword("Dormasa@123"),
                    Role = "Landlord",
                    IsIdVerified = true,
                    AccountStatus = "Active"
                }
            };

            db.Users.AddRange(demoUsers);
            await db.SaveChangesAsync();
        }
    }
}