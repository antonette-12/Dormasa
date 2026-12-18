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

        private static async Task<(AppUser Student, AppUser FirstLandlord, AppUser Outsider, Conversation FirstThread)> SeedMessagingDataAsync(ApplicationDbContext db)
        {
            var student = new AppUser
            {
                FullName = "Haytham Ezio",
                Email = "haytham.ezio@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Student",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var jhunalyn = new AppUser
            {
                FullName = "Jhunalyn Batumbakal",
                Email = "jhunalyn.batumbakal@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var lucio = new AppUser
            {
                FullName = "Lucio Margallo",
                Email = "lucio.margallo@gmail.com",
                PasswordHash = "salt.hash",
                Role = "Landlord",
                IsIdVerified = true,
                AccountStatus = "Active"
            };

            var outsider = new AppUser
            {
                FullName = "Malou Wang",
                Email = "malou.wang@gmail.com",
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

            db.Users.AddRange(student, jhunalyn, lucio, outsider);
            db.Universities.Add(pup);
            await db.SaveChangesAsync();

            var studio = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = jhunalyn.Id,
                Title = "Studio Type Apartment",
                AccommodationType = "Apartment",
                DormType = "Co-ed",
                RoomType = "Private",
                MonthlyRent = 7500m,
                DistanceMeters = 250,
                Address = "1920 Road 5, Sta. Mesa"
            };

            var bedspace = new Accommodation
            {
                UniversityId = pup.Id,
                LandlordId = lucio.Id,
                Title = "Pureza Student Bedspace",
                AccommodationType = "Bedspace",
                DormType = "Male-only",
                RoomType = "Shared",
                MonthlyRent = 2800m,
                DistanceMeters = 400,
                Address = "Pureza St., Sta. Mesa"
            };

            db.Accommodations.AddRange(studio, bedspace);
            await db.SaveChangesAsync();

            var threadFirst = new Conversation
            {
                StudentId = student.Id,
                LandlordId = jhunalyn.Id,
                AccommodationId = studio.Id,
                LastMessageAt = DateTime.UtcNow
            };

            var threadSecond = new Conversation
            {
                StudentId = student.Id,
                LandlordId = lucio.Id,
                AccommodationId = bedspace.Id,
                LastMessageAt = DateTime.UtcNow.AddDays(-1)
            };

            db.Conversations.AddRange(threadFirst, threadSecond);
            await db.SaveChangesAsync();

            db.ChatMessages.AddRange(
                new ChatMessage
                {
                    ConversationId = threadFirst.Id,
                    SenderId = jhunalyn.Id,
                    Content = "Yes, slots are open for viewing.",
                    IsRead = false,
                    SentAt = DateTime.UtcNow.AddMinutes(-5)
                },
                new ChatMessage
                {
                    ConversationId = threadFirst.Id,
                    SenderId = jhunalyn.Id,
                    Content = "Saturday at 2 PM works. Please bring a valid ID.",
                    IsRead = false,
                    SentAt = DateTime.UtcNow.AddMinutes(-2)
                },
                new ChatMessage
                {
                    ConversationId = threadSecond.Id,
                    SenderId = lucio.Id,
                    Content = "The male-only room still has one slot open.",
                    IsRead = true,
                    SentAt = DateTime.UtcNow.AddDays(-1)
                });

            await db.SaveChangesAsync();
            return (student, jhunalyn, outsider, threadFirst);
        }

        [Test]
        public void ComputeInitials_VariousNames_ReturnsExpectedTwoLetterInitials()
        {
            Assert.That(MessagingService.ComputeInitials("Jhunalyn Batumbakal"), Is.EqualTo("JB"));
            Assert.That(MessagingService.ComputeInitials("Lucio Margallo"), Is.EqualTo("LM"));
            Assert.That(MessagingService.ComputeInitials("Fretty Mae Domingo"), Is.EqualTo("FM"));
        }

        [Test]
        public async Task GetInboxAsync_WithUnreadMessages_ComputesUnreadBadgesAndFiltersUnreadTab()
        {
            using var db = CreateInMemoryContext();
            var (student, _, _, _) = await SeedMessagingDataAsync(db);
            var service = new MessagingService(db);

            MessagesViewModel allInbox = await service.GetInboxAsync(student.Id);
            MessagesViewModel unreadInbox = await service.GetInboxAsync(student.Id, unreadOnly: true);

            Assert.That(allInbox.Threads.Count, Is.EqualTo(2));
            Assert.That(allInbox.UnreadThreadCount, Is.EqualTo(1));
            Assert.That(allInbox.Threads.First().UnreadCount, Is.EqualTo(2));
            Assert.That(unreadInbox.Threads.Count, Is.EqualTo(1));
            Assert.That(unreadInbox.Threads.First().PartnerName, Is.EqualTo("Jhunalyn Batumbakal"));
        }

        [Test]
        public async Task SendMessageAsync_ParticipantSendsReply_AddsMessageAndMarksIncomingRead()
        {
            using var db = CreateInMemoryContext();
            var (student, _, _, firstThread) = await SeedMessagingDataAsync(db);
            var service = new MessagingService(db);

            ChatMessage? sent = await service.SendMessageAsync(student.Id, firstThread.Id, "See you on Saturday!");
            MessagesViewModel updatedInbox = await service.GetInboxAsync(student.Id, firstThread.Id);

            Assert.That(sent, Is.Not.Null);
            Assert.That(sent!.Content, Is.EqualTo("See you on Saturday!"));
            Assert.That(updatedInbox.UnreadThreadCount, Is.EqualTo(0));
            Assert.That(updatedInbox.ActiveMessages.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task SendMessageAsync_UnauthorizedOutsider_ReturnsNull()
        {
            using var db = CreateInMemoryContext();
            var (_, _, outsider, firstThread) = await SeedMessagingDataAsync(db);
            var service = new MessagingService(db);

            ChatMessage? sent = await service.SendMessageAsync(outsider.Id, firstThread.Id, "Trying to post");

            Assert.That(sent, Is.Null);
        }
    }
}
