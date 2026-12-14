using Dormasa.Web.Data;
using Dormasa.Web.Models;
using Dormasa.Web.Services;
using Dormasa.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Dormasa.Tests
{
    [TestFixture]
    public class NotificationTests
    {
        private ApplicationDbContext _db = null!;
        private NotificationService _service = null!;
        private int _studentId;
        private int _landlordId;
        private int _unreadMessageNotifId;

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"DormasaNotificationsTest_{Guid.NewGuid()}")
                .Options;

            _db = new ApplicationDbContext(options);

            var student = new AppUser
            {
                FullName = "Juan Dela Cruz",
                Email = "student@school.edu",
                PasswordHash = "hash",
                Role = "Student",
                IsIdVerified = true
            };

            var landlord = new AppUser
            {
                FullName = "Ana R.",
                Email = "ana@dormasa.ph",
                PasswordHash = "hash",
                Role = "Landlord",
                IsIdVerified = true
            };

            _db.Users.AddRange(student, landlord);
            await _db.SaveChangesAsync();

            _studentId = student.Id;
            _landlordId = landlord.Id;

            DateTime now = DateTime.UtcNow;

            var n1 = new UserNotification
            {
                UserId = student.Id,
                Category = "Messages",
                IconType = "message",
                TimeGroup = "Today",
                Title = "Ana R. sent you a message",
                Body = "Great, Saturday at 2 PM. Please bring a valid ID.",
                TimeLabel = "10:24 AM",
                ActionLabel = "Reply",
                ActionUrl = "/Messages",
                IsRead = false,
                CreatedAt = now.AddMinutes(-10)
            };

            var n2 = new UserNotification
            {
                UserId = student.Id,
                Category = "Requests",
                IconType = "approved",
                TimeGroup = "Today",
                Title = "Your rental request was approved",
                Body = "Luna Residences · Move-in Jan 2027",
                TimeLabel = "9:05 AM",
                ActionLabel = "View details",
                ActionUrl = "/Listings/Details/5",
                IsRead = false,
                CreatedAt = now.AddHours(-1)
            };

            var n3 = new UserNotification
            {
                UserId = student.Id,
                Category = "Reviews",
                IconType = "star",
                TimeGroup = "This week",
                Title = "How was your stay at Rizal Bedspace?",
                Body = "Your stay has ended.",
                TimeLabel = "Mon",
                ActionLabel = "Write a review",
                ActionUrl = "/Listings/WriteReview/6",
                IsRead = false,
                CreatedAt = now.AddDays(-2)
            };

            var n4 = new UserNotification
            {
                UserId = student.Id,
                Category = "System",
                IconType = "verified",
                TimeGroup = "Earlier",
                Title = "Your account is verified",
                Body = "You can now rent, message and review.",
                TimeLabel = "Dec 3",
                IsRead = true,
                CreatedAt = now.AddDays(-10)
            };

            var landlordUnread = new UserNotification
            {
                UserId = landlord.Id,
                Category = "Requests",
                IconType = "approved",
                TimeGroup = "Today",
                Title = "New rental request",
                Body = "Juan D. requested Sampaguita Dorm.",
                TimeLabel = "8:15 AM",
                IsRead = false,
                CreatedAt = now.AddMinutes(-30)
            };

            _db.Notifications.AddRange(n1, n2, n3, n4, landlordUnread);
            await _db.SaveChangesAsync();

            _unreadMessageNotifId = n1.Id;
            _service = new NotificationService(_db);
        }

        [TearDown]
        public void TearDown()
        {
            _db.Dispose();
        }

        [Test]
        public async Task GetBellSummaryAsync_ReturnsUnreadCountAndTopThreeUnreadItems()
        {
            NotificationBellViewModel bell = await _service.GetBellSummaryAsync(_studentId, maxItems: 3);

            Assert.That(bell.UnreadCount, Is.EqualTo(3));
            Assert.That(bell.RecentItems.Count, Is.EqualTo(3));
            Assert.That(bell.RecentItems.All(i => !i.IsRead), Is.True);
            Assert.That(bell.RecentItems[0].Title, Is.EqualTo("Ana R. sent you a message"));
        }

        [Test]
        public async Task GetNotificationsPageAsync_AllAndCategoryFilter_GroupsIntoOrderedTimeBuckets()
        {
            NotificationsPageViewModel allPage = await _service.GetNotificationsPageAsync(_studentId, "All");

            Assert.That(allPage.UnreadCount, Is.EqualTo(3));
            Assert.That(allPage.Groups.Select(g => g.GroupTitle), Is.EqualTo(new[] { "Today", "This week", "Earlier" }));

            NotificationsPageViewModel requestsOnly = await _service.GetNotificationsPageAsync(_studentId, "Requests");
            Assert.That(requestsOnly.Groups.Count, Is.EqualTo(1));
            Assert.That(requestsOnly.Groups[0].Items.Count, Is.EqualTo(1));
            Assert.That(requestsOnly.Groups[0].Items[0].Title, Is.EqualTo("Your rental request was approved"));
        }

        [Test]
        public async Task MarkAsReadAndGetUrlAsync_ValidNotification_MarksReadAndReturnsActionUrl()
        {
            string? url = await _service.MarkAsReadAndGetUrlAsync(_studentId, _unreadMessageNotifId);

            Assert.That(url, Is.EqualTo("/Messages"));

            UserNotification updated = await _db.Notifications.FirstAsync(n => n.Id == _unreadMessageNotifId);
            Assert.That(updated.IsRead, Is.True);
        }

        [Test]
        public async Task MarkAllAsReadAsync_ClearsTargetUsersUnreadWithoutAffectingOtherUsers()
        {
            int cleared = await _service.MarkAllAsReadAsync(_studentId);

            Assert.That(cleared, Is.EqualTo(3));
            Assert.That(await _db.Notifications.CountAsync(n => n.UserId == _studentId && !n.IsRead), Is.EqualTo(0));
            Assert.That(await _db.Notifications.CountAsync(n => n.UserId == _landlordId && !n.IsRead), Is.EqualTo(1));
        }
    }
}