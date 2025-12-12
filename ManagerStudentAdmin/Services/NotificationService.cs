using ManagerStudentAdmin.Data;
using ManagerStudentAdmin.Models;
using Microsoft.EntityFrameworkCore;

namespace ManagerStudentAdmin.Services
{
  public interface INotificationService
    {
      Task SendNotificationAsync(string userId, string title, string message, string type = "Info", string? link = null, string? senderUserId = null, string? attachmentPath = null, string? attachmentName = null);
        Task SendToRoleAsync(string role, string title, string message, string type = "Info", string? link = null, string? senderUserId = null, string? attachmentPath = null, string? attachmentName = null);
Task SendToMultipleUsersAsync(List<string> userIds, string title, string message, string type = "Info", string? link = null, string? senderUserId = null, string? attachmentPath = null, string? attachmentName = null);
   Task<List<Notification>> GetUserNotificationsAsync(string userId, int count = 10);
  Task<int> GetUnreadCountAsync(string userId);
    Task MarkAsReadAsync(int notificationId);
   Task MarkAllAsReadAsync(string userId);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<NotificationService> _logger;

      public NotificationService(ApplicationDbContext context, ILogger<NotificationService> logger)
        {
   _context = context;
    _logger = logger;
  }

        public async Task SendNotificationAsync(string userId, string title, string message, string type = "Info", string? link = null, string? senderUserId = null, string? attachmentPath = null, string? attachmentName = null)
        {
          try
  {
    var notification = new Notification
      {
 UserId = userId,
            Title = title,
 Message = message,
          Type = type,
      Link = link,
          SenderUserId = senderUserId,
         AttachmentPath = attachmentPath,
       AttachmentName = attachmentName,
CreatedDate = DateTime.Now,
      IsRead = false
  };

            _context.Notifications.Add(notification);
       await _context.SaveChangesAsync();

   _logger.LogInformation($"Notification sent to user {userId}: {title}");
       }
        catch (Exception ex)
            {
    _logger.LogError(ex, $"Error sending notification to user {userId}");
}
        }

 public async Task SendToRoleAsync(string role, string title, string message, string type = "Info", string? link = null, string? senderUserId = null, string? attachmentPath = null, string? attachmentName = null)
    {
  try
{
      // Lấy tất cả users có role này
  var users = await _context.Users
     .Where(u => u.IsActive && u.IsApproved)
    .ToListAsync();

     foreach (var user in users)
    {
  var userRoles = await _context.UserRoles
  .Where(ur => ur.UserId == user.Id)
   .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
  .ToListAsync();

     if (userRoles.Contains(role))
        {
          await SendNotificationAsync(user.Id, title, message, type, link, senderUserId, attachmentPath, attachmentName);
         }
 }

     _logger.LogInformation($"Notification sent to all users with role {role}");
            }
     catch (Exception ex)
       {
  _logger.LogError(ex, $"Error sending notification to role {role}");
      }
     }

     public async Task SendToMultipleUsersAsync(List<string> userIds, string title, string message, string type = "Info", string? link = null, string? senderUserId = null, string? attachmentPath = null, string? attachmentName = null)
        {
            try
            {
        foreach (var userId in userIds)
   {
  await SendNotificationAsync(userId, title, message, type, link, senderUserId, attachmentPath, attachmentName);
  }

          _logger.LogInformation($"Notification sent to {userIds.Count} users: {title}");
 }
          catch (Exception ex)
       {
    _logger.LogError(ex, $"Error sending notification to multiple users");
            }
      }

public async Task<List<Notification>> GetUserNotificationsAsync(string userId, int count = 10)
 {
      return await _context.Notifications
         .Where(n => n.UserId == userId)
 .OrderByDescending(n => n.CreatedDate)
        .Take(count)
.Include(n => n.Sender)
  .ToListAsync();
        }

   public async Task<int> GetUnreadCountAsync(string userId)
        {
       return await _context.Notifications
      .Where(n => n.UserId == userId && !n.IsRead)
 .CountAsync();
   }

      public async Task MarkAsReadAsync(int notificationId)
        {
var notification = await _context.Notifications.FindAsync(notificationId);
         if (notification != null)
     {
         notification.IsRead = true;
await _context.SaveChangesAsync();
         }
        }

        public async Task MarkAllAsReadAsync(string userId)
        {
      var notifications = await _context.Notifications
      .Where(n => n.UserId == userId && !n.IsRead)
    .ToListAsync();

     foreach (var notification in notifications)
   {
      notification.IsRead = true;
        }

  await _context.SaveChangesAsync();
        }
    }
}
