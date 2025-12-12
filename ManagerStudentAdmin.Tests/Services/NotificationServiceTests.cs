using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ManagerStudentAdmin.Tests.Services;

public class NotificationServiceTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task SendNotificationAsync_PersistsNotificationForUser()
    {
        using var context = CreateContext();
        var user = CreateUser("user-1", "User One");
        context.Users.Add(user);
        await context.SaveChangesAsync();

        var service = new NotificationService(context, NullLogger<NotificationService>.Instance);

        await service.SendNotificationAsync(user.Id, "Test", "Body", "Info");

        var notification = await context.Notifications.SingleAsync();
        Assert.Equal(user.Id, notification.UserId);
        Assert.Equal("Test", notification.Title);
        Assert.False(notification.IsRead);
    }

    [Fact]
    public async Task MarkAllAsReadAsync_UpdatesAllUnreadNotifications()
    {
        using var context = CreateContext();
        var user = CreateUser("user-1", "User One");
        context.Users.Add(user);
        context.Notifications.AddRange(
            new Notification { NotificationId = 1, UserId = user.Id, Title = "A", Message = "1", IsRead = false, CreatedDate = DateTime.Now },
            new Notification { NotificationId = 2, UserId = user.Id, Title = "B", Message = "2", IsRead = false, CreatedDate = DateTime.Now }
        );
        await context.SaveChangesAsync();

        var service = new NotificationService(context, NullLogger<NotificationService>.Instance);

        await service.MarkAllAsReadAsync(user.Id);

        var unreadCount = await context.Notifications.CountAsync(n => !n.IsRead);
        Assert.Equal(0, unreadCount);
    }

    [Fact]
    public async Task SendToMultipleUsersAsync_AddsNotificationPerRecipient()
    {
        using var context = CreateContext();
        var userA = CreateUser("user-1", "User One");
        var userB = CreateUser("user-2", "User Two");
        context.Users.AddRange(userA, userB);
        await context.SaveChangesAsync();

        var service = new NotificationService(context, NullLogger<NotificationService>.Instance);

        await service.SendToMultipleUsersAsync(new List<string> { userA.Id, userB.Id }, "Batch", "Body");

        var notifications = await context.Notifications.ToListAsync();
        Assert.Equal(2, notifications.Count);
        Assert.All(notifications, n => Assert.Equal("Batch", n.Title));
    }

    private static ApplicationUser CreateUser(string id, string fullName)
        => new()
        {
            Id = id,
            UserName = $"{fullName.Replace(" ", "").ToLower()}@example.com",
            Email = $"{fullName.Replace(" ", "").ToLower()}@example.com",
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = true,
            IsApproved = true
        };
}

