using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.Services;

namespace ManagerStudentAdmin.ViewComponents
{
    public class NotificationBadgeViewModel
    {
        public int UnreadCount { get; set; }
        public List<Notification> Notifications { get; set; } = new();
    }

    public class NotificationBadgeViewComponent : ViewComponent
    {
        private readonly INotificationService _notificationService;
        private readonly UserManager<ApplicationUser> _userManager;

        public NotificationBadgeViewComponent(INotificationService notificationService, UserManager<ApplicationUser> userManager)
        {
            _notificationService = notificationService;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            if (user == null)
            {
                return View(new NotificationBadgeViewModel());
            }

            var unreadCount = await _notificationService.GetUnreadCountAsync(user.Id);
            var recentNotifications = await _notificationService.GetUserNotificationsAsync(user.Id, 5);

            var model = new NotificationBadgeViewModel
            {
                UnreadCount = unreadCount,
                Notifications = recentNotifications
            };

            return View(model);
        }
    }
}
