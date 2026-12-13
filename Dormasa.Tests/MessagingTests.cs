using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class MessagingTests
    {
        private static ApplicationDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private static async Task<(AppUser Student, AppUser Ana, AppUser Outsider, Conversation ThreadAna)> SeedMessagingDataAsync(ApplicationDbContext db)
        {
            var student = new AppUser
            {
                FullName = "Juan Dela Cruz",
                Email = "student@school.edu",
                PasswordHash = "salt.hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var ana = new AppUser
            {
                FullName = "Ana R.",
                Email = "ana.r@dormasa.ph",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var rey = new AppUser
            {
                FullName = "Rey T.",
                Email = "rey.t@dormasa.ph",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var outsider = new AppUser
            {
                FullName = "Other Student",
                Email = "other@school.edu",
                PasswordHash = "salt.hash",
                Role = "Student",
                AccountStatus = "Active"
            };

            var pup = new University
            {
                Name = "Polytechnic University of the Philippines",
                ShortName = "PUP Sta. Mesa",
                Area = "Sta. Mesa, Manila"
            };

            db.Users.AddRange(student, ana, rey, outsider);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            var sampaguita = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = ana.Id,
                Title = "Sampaguita Dorm",
                AccommodationType = "Dorm",
                DormType = "Female-only",
                RoomType = "Shared",
                MonthlyRent = 4500m,
                DistanceMeters = 250,
                Address = "Teresa St."
            };

            var mabini = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = rey.Id,
                Title = "Mabini Bedspaces",
                AccommodationType = "Bedspace",
                DormType = "Male-only",
                RoomType = "Shared",
                MonthlyRent = 2800m,
                DistanceMeters = 400,
                Address = "Mabini St."
            };

            db.Accommodations.AddRange(sampaguita, mabini);
            await db.SaveChangesAsync();

            var threadAna = new Conversation
            {
                StudentId = student.Id,
                LandlordId = ana.Id,
                AccommodationId = sampaguita.Id,
                LastMessageAt = DateTime.UtcNow
            };

            var threadRey = new Conversation
            {
                StudentId = student.Id,
                LandlordId = rey.Id,
                AccommodationId = mabini.Id,
                LastMessageAt = DateTime.UtcNow.AddDays(-1)
            };

            db.Conversations.AddRange(threadAna, threadRey);
            await db.SaveChangesAsync();

            db.ChatMessages.AddRange(
                new ChatMessage
                {
                    ConversationId = threadAna.Id,
                    SenderId = ana.Id,
                    Content = "Yes, 3 slots are left.",
                    IsRead = false,
                    SentAt = DateTime.UtcNow.AddMinutes(-5)
                },
                new ChatMessage
                {
                    ConversationId = threadAna.Id,
                    SenderId = ana.Id,
                    Content = "Great, Saturday at 2 PM. Please bring a valid ID.",
                    IsRead = false,
                    SentAt = DateTime.UtcNow.AddMinutes(-2)
                },
                new ChatMessage
                {
                    ConversationId = threadRey.Id,
                    SenderId = rey.Id,
                    Content = "The male-only room still has one slot open.",
                    IsRead = true,
                    SentAt = DateTime.UtcNow.AddDays(-1)
                });

            await db.SaveChangesAsync();
            return (student, ana, outsider, threadAna);
        }

        [Test]
        public void ComputeInitials_VariousNames_ReturnsExpectedTwoLetterInitials()
        {
            Assert.That(MessagingService.ComputeInitials("Ana R."), Is.EqualTo("AR"));
            Assert.That(MessagingService.ComputeInitials("Rey T."), Is.EqualTo("RT"));
            Assert.That(MessagingService.ComputeInitials("Juan Dela Cruz"), Is.EqualTo("JD"));
        }

        [Test]
        public async Task GetInboxAsync_WithUnreadMessages_ComputesUnreadBadgesAndFiltersUnreadTab()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (student, _, _, _) = await SeedMessagingDataAsync(db);
            var service = new MessagingService(db);

            // Act
            MessagesViewModel allInbox = await service.GetInboxAsync(student.Id);
            MessagesViewModel unreadInbox = await service.GetInboxAsync(student.Id, unreadOnly: true);

            // Assert
            Assert.That(allInbox.Threads.Count, Is.EqualTo(2));
            Assert.That(allInbox.UnreadThreadCount, Is.EqualTo(1));
            Assert.That(allInbox.Threads.First().UnreadCount, Is.EqualTo(2));
            Assert.That(unreadInbox.Threads.Count, Is.EqualTo(1));
            Assert.That(unreadInbox.Threads.First().PartnerName, Is.EqualTo("Ana R."));
        }

        [Test]
        public async Task SendMessageAsync_ParticipantSendsReply_AddsMessageAndMarksIncomingRead()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (student, _, _, threadAna) = await SeedMessagingDataAsync(db);
            var service = new MessagingService(db);

            // Act
            ChatMessage? sent = await service.SendMessageAsync(student.Id, threadAna.Id, "See you on Saturday!");
            MessagesViewModel updatedInbox = await service.GetInboxAsync(student.Id, threadAna.Id);

            // Assert
            Assert.That(sent, Is.Not.Null);
            Assert.That(sent!.Content, Is.EqualTo("See you on Saturday!"));
            Assert.That(updatedInbox.UnreadThreadCount, Is.EqualTo(0));
            Assert.That(updatedInbox.ActiveMessages.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task SendMessageAsync_UnauthorizedOutsider_ReturnsNull()
        {
            // Arrange
            using var db = CreateInMemoryContext();
            var (_, _, outsider, threadAna) = await SeedMessagingDataAsync(db);
            var service = new MessagingService(db);

            // Act
            ChatMessage? sent = await service.SendMessageAsync(outsider.Id, threadAna.Id, "Trying to post");

            // Assert
            Assert.That(sent, Is.Null);
        }
    }
}