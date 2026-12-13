using Dormasa.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Web.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<AppUser> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Enforcing SQL Integrity Constraints (UNIQUE, CHECK, DEFAULT)
            modelBuilder.Entity<AppUser>(entity =>
            {
                entity.ToTable("Users", t =>
                {
                    t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('Student', 'Landlord', 'Admin')");
                    t.HasCheckConstraint("CK_Users_AccountStatus", "[AccountStatus] IN ('Active', 'Pending', 'Suspended')");
                });

                entity.HasIndex(u => u.Email).IsUnique();
                entity.Property(u => u.AccountStatus).HasDefaultValue("Active");
                entity.Property(u => u.IsIdVerified).HasDefaultValue(false);
                entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            });
        }
    }
}