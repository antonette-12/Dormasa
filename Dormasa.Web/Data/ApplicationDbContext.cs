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
        public DbSet<IdVerification> IdVerifications { get; set; }
        public DbSet<University> Universities { get; set; }
        public DbSet<Accommodation> Accommodations { get; set; }
        public DbSet<SavedListing> SavedListings { get; set; }
        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<TenantReview> TenantReviews { get; set; }
        public DbSet<RentalRequest> RentalRequests { get; set; }
        public DbSet<UserNotification> Notifications { get; set; }
        public DbSet<ViewingBooking> ViewingBookings { get; set; }
        public DbSet<LandlordViewingSetting> LandlordViewingSettings { get; set; }
        public DbSet<EmailVerificationCode> EmailVerificationCodes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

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
                entity.Property(u => u.NotifyNewMessages).HasDefaultValue(true);
                entity.Property(u => u.NotifyRentalUpdates).HasDefaultValue(true);
                entity.Property(u => u.NotifyTips).HasDefaultValue(false);
                entity.Property(u => u.ReportsAgainstCount).HasDefaultValue(0);
                entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(u => u.PreferredUniversity)
                    .WithMany()
                    .HasForeignKey(u => u.PreferredUniversityId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<IdVerification>(entity =>
            {
                entity.ToTable("IdVerifications", t =>
                {
                    t.HasCheckConstraint("CK_IdVerifications_Status", "[Status] IN ('Pending', 'Approved', 'Rejected')");
                });

                entity.Property(v => v.Status).HasDefaultValue("Pending");
                entity.Property(v => v.IsResubmitted).HasDefaultValue(false);
                entity.Property(v => v.SubmittedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(v => v.User)
                    .WithMany()
                    .HasForeignKey(v => v.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<University>(entity =>
            {
                entity.ToTable("Universities");
                entity.HasIndex(u => u.ShortName).IsUnique();
                entity.Property(u => u.Latitude).HasDefaultValue(14.5979);
                entity.Property(u => u.Longitude).HasDefaultValue(121.0108);
            });

            modelBuilder.Entity<Accommodation>(entity =>
            {
                entity.ToTable("Accommodations", t =>
                {
                    t.HasCheckConstraint("CK_Accommodations_Type", "[AccommodationType] IN ('Dorm', 'Bedspace', 'Condo unit', 'Apartment')");
                    t.HasCheckConstraint("CK_Accommodations_DormType", "[DormType] IN ('Male-only', 'Female-only', 'Co-ed')");
                    t.HasCheckConstraint("CK_Accommodations_RoomType", "[RoomType] IN ('Private', 'Shared')");
                    t.HasCheckConstraint("CK_Accommodations_ListingStatus", "[ListingStatus] IN ('Active', 'Full', 'Draft', 'Paused')");
                    t.HasCheckConstraint("CK_Accommodations_Rent", "[MonthlyRent] > 0");
                    t.HasCheckConstraint("CK_Accommodations_Distance", "[DistanceMeters] >= 0");
                    t.HasCheckConstraint("CK_Accommodations_Rating", "[AverageRating] >= 0 AND [AverageRating] <= 5");
                });

                entity.Property(a => a.MonthlyRent).HasPrecision(10, 2);
                entity.Property(a => a.AverageRating).HasPrecision(3, 2);
                entity.Property(a => a.BedsPerRoom).HasDefaultValue(4);
                entity.Property(a => a.AdvancePaymentTerms).HasDefaultValue("1 month");
                entity.Property(a => a.ListingStatus).HasDefaultValue("Active");
                entity.Property(a => a.IsActive).HasDefaultValue(true);
                entity.Property(a => a.IsReported).HasDefaultValue(false);
                entity.Property(a => a.AvailableSlots).HasDefaultValue(3);
                entity.Property(a => a.TotalSlots).HasDefaultValue(12);
                entity.Property(a => a.RoomCapacityLabel).HasDefaultValue("Shared, 4 per room");
                entity.Property(a => a.DepositTerms).HasDefaultValue("1 month");
                entity.Property(a => a.AmenitiesCsv).HasDefaultValue("Free Wi-Fi,Laundry area,Study area,CCTV and guard,Shared kitchen,Water included");
                entity.Property(a => a.PhotoCount).HasDefaultValue(6);
                entity.Property(a => a.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(a => a.University)
                    .WithMany(u => u.Accommodations)
                    .HasForeignKey(a => a.UniversityId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Landlord)
                    .WithMany()
                    .HasForeignKey(a => a.LandlordId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SavedListing>(entity =>
            {
                entity.ToTable("SavedListings");
                entity.HasIndex(s => new { s.UserId, s.AccommodationId }).IsUnique();
                entity.Property(s => s.SavedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(s => s.User)
                    .WithMany()
                    .HasForeignKey(s => s.UserId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(s => s.Accommodation)
                    .WithMany()
                    .HasForeignKey(s => s.AccommodationId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Conversation>(entity =>
            {
                entity.ToTable("Conversations");
                entity.HasIndex(c => new { c.StudentId, c.LandlordId, c.AccommodationId }).IsUnique();
                entity.Property(c => c.LastMessageAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(c => c.Student)
                    .WithMany()
                    .HasForeignKey(c => c.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Landlord)
                    .WithMany()
                    .HasForeignKey(c => c.LandlordId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Accommodation)
                    .WithMany()
                    .HasForeignKey(c => c.AccommodationId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<ChatMessage>(entity =>
            {
                entity.ToTable("ChatMessages");
                entity.Property(m => m.IsRead).HasDefaultValue(false);
                entity.Property(m => m.SentAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(m => m.Conversation)
                    .WithMany(c => c.Messages)
                    .HasForeignKey(m => m.ConversationId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(m => m.Sender)
                    .WithMany()
                    .HasForeignKey(m => m.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<TenantReview>(entity =>
            {
                entity.ToTable("TenantReviews", t =>
                {
                    t.HasCheckConstraint("CK_TenantReviews_Rating", "[Rating] >= 1 AND [Rating] <= 5");
                    t.HasCheckConstraint("CK_TenantReviews_HelpfulCount", "[HelpfulCount] >= 0");
                    t.HasCheckConstraint("CK_TenantReviews_ModerationStatus", "[ModerationStatus] IN ('Published', 'Reported', 'Removed')");
                });

                entity.Property(r => r.HelpfulCount).HasDefaultValue(0);
                entity.Property(r => r.ModerationStatus).HasDefaultValue("Published");
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(r => r.Accommodation)
                    .WithMany(a => a.Reviews)
                    .HasForeignKey(r => r.AccommodationId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RentalRequest>(entity =>
            {
                entity.ToTable("RentalRequests", t =>
                {
                    t.HasCheckConstraint("CK_RentalRequests_Status", "[Status] IN ('Pending', 'Approved', 'Declined')");
                });

                entity.Property(r => r.MoveInLabel).HasDefaultValue("Jan 2027");
                entity.Property(r => r.Status).HasDefaultValue("Pending");
                entity.Property(r => r.RequestedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(r => r.Accommodation)
                    .WithMany()
                    .HasForeignKey(r => r.AccommodationId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(r => r.Student)
                    .WithMany()
                    .HasForeignKey(r => r.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<UserNotification>(entity =>
            {
                entity.ToTable("Notifications", t =>
                {
                    t.HasCheckConstraint(
                        "CK_Notifications_Category",
                        "[Category] IN ('Messages', 'Requests', 'Reviews', 'System')");
                });

                entity.Property(n => n.IsRead).HasDefaultValue(false);
                entity.Property(n => n.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(n => n.User)
                    .WithMany()
                    .HasForeignKey(n => n.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ViewingBooking>(entity =>
            {
                entity.ToTable("ViewingBookings", t =>
                {
                    t.HasCheckConstraint(
                        "CK_ViewingBookings_Status",
                        "[Status] IN ('Pending', 'Confirmed', 'Completed', 'Cancelled', 'Declined')");
                    t.HasCheckConstraint(
                        "CK_ViewingBookings_Visitors",
                        "[VisitorCount] >= 1 AND [VisitorCount] <= 3");
                });

                entity.Property(v => v.VisitorCount).HasDefaultValue(1);
                entity.Property(v => v.Status).HasDefaultValue("Pending");
                entity.Property(v => v.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(v => v.Accommodation)
                    .WithMany()
                    .HasForeignKey(v => v.AccommodationId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(v => v.Student)
                    .WithMany()
                    .HasForeignKey(v => v.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(v => v.Landlord)
                    .WithMany()
                    .HasForeignKey(v => v.LandlordId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<LandlordViewingSetting>(entity =>
            {
                entity.ToTable("LandlordViewingSettings", t =>
                {
                    t.HasCheckConstraint(
                        "CK_LandlordViewingSettings_Hours",
                        "[StartHour] >= 6 AND [EndHour] <= 21 AND [StartHour] < [EndHour]");
                    t.HasCheckConstraint(
                        "CK_LandlordViewingSettings_Slots",
                        "[SlotsPerHour] >= 1 AND [SlotsPerHour] <= 5");
                });

                entity.HasIndex(s => s.LandlordId).IsUnique();
                entity.Property(s => s.StartHour).HasDefaultValue(9);
                entity.Property(s => s.EndHour).HasDefaultValue(17);
                entity.Property(s => s.IsSundayOpen).HasDefaultValue(false);
                entity.Property(s => s.VisitLengthMinutes).HasDefaultValue(30);
                entity.Property(s => s.SlotsPerHour).HasDefaultValue(1);

                entity.HasOne(s => s.Landlord)
                    .WithMany()
                    .HasForeignKey(s => s.LandlordId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<EmailVerificationCode>(entity =>
            {
                entity.ToTable("EmailVerificationCodes", t =>
                {
                    t.HasCheckConstraint(
                        "CK_EmailVerificationCodes_Purpose",
                        "[Purpose] IN ('Login', 'Register')");
                });

                entity.HasIndex(e => new { e.Email, e.Purpose });
                entity.Property(e => e.IsUsed).HasDefaultValue(false);
                entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            });
        }
    }
}