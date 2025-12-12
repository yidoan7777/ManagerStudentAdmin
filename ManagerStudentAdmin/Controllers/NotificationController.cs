using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.Services;
using Microsoft.EntityFrameworkCore;

namespace ManagerStudentAdmin.Controllers
{
    [Authorize]
    public class NotificationController : Controller
    {
   private readonly INotificationService _notificationService;
     private readonly UserManager<ApplicationUser> _userManager;
     private readonly ApplicationDbContext _context;
   private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly ILogger<NotificationController> _logger;

   public NotificationController(
     INotificationService notificationService, 
    UserManager<ApplicationUser> userManager,
         ApplicationDbContext context,
     IWebHostEnvironment webHostEnvironment,
   ILogger<NotificationController> logger)
  {
       _notificationService = notificationService;
 _userManager = userManager;
         _context = context;
            _webHostEnvironment = webHostEnvironment;
 _logger = logger;
        }

   // GET: Notification/Index
        public async Task<IActionResult> Index()
      {
      var user = await _userManager.GetUserAsync(User);
   if (user == null) return RedirectToAction("Login", "Account");

 var notifications = await _notificationService.GetUserNotificationsAsync(user.Id, 50);
  return View(notifications);
  }

 // POST: Notification/MarkAsRead
        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
   {
 await _notificationService.MarkAsReadAsync(id);
         return RedirectToAction(nameof(Index));
        }

// POST: Notification/MarkAllAsRead
   [HttpPost]
  public async Task<IActionResult> MarkAllAsRead()
  {
       var user = await _userManager.GetUserAsync(User);
       if (user == null) return RedirectToAction("Login", "Account");

await _notificationService.MarkAllAsReadAsync(user.Id);
     return RedirectToAction(nameof(Index));
    }

  // GET: Notification/GetUnreadCount - API endpoint
        [HttpGet]
        public async Task<IActionResult> GetUnreadCount()
        {
var user = await _userManager.GetUserAsync(User);
  if (user == null) return Json(new { count = 0 });

     var count = await _notificationService.GetUnreadCountAsync(user.Id);
return Json(new { count });
     }

// GET: Notification/Send - Admin và Teacher có thể gửi thông báo
      [Authorize(Roles = "Admin,Teacher")]
   [HttpGet]
public async Task<IActionResult> Send()
  {
   var user = await _userManager.GetUserAsync(User);
      var roles = await _userManager.GetRolesAsync(user!);
      
            ViewBag.UserRole = roles.FirstOrDefault();
         ViewBag.IsAdmin = roles.Contains("Admin");
            ViewBag.IsTeacher = roles.Contains("Teacher");
       
   return View();
        }

  // POST: Notification/Send
     [Authorize(Roles = "Admin,Teacher")]
 [HttpPost]
   [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(
          string recipientType, 
string? specificUserIds,
 string title, 
          string message, 
        IFormFile? attachmentFile)
{
if (!ModelState.IsValid)
   {
     return View();
   }

var sender = await _userManager.GetUserAsync(User);
    var senderRoles = await _userManager.GetRolesAsync(sender!);
        bool isAdmin = senderRoles.Contains("Admin");
        bool isTeacher = senderRoles.Contains("Teacher");

  // Mặc định Type = "Info" và Link = null
   string type = "Info";
string? link = null;

  // Kiểm tra quyền: Teacher chỉ được gửi cho Student
    if (isTeacher && !isAdmin && recipientType != "AllStudents" && recipientType != "SpecificUsers")
     {
     TempData["ErrorMessage"] = "Teachers can only send notifications to students!";
           ViewBag.UserRole = senderRoles.FirstOrDefault();
                ViewBag.IsAdmin = isAdmin;
 ViewBag.IsTeacher = isTeacher;
   return View();
   }

    try
    {
  // Xử lý file đính kèm
    string? attachmentPath = null;
      string? attachmentName = null;

           if (attachmentFile != null && attachmentFile.Length > 0)
 {
   // Kiểm tra kích thước file (max 10MB)
  if (attachmentFile.Length > 10 * 1024 * 1024)
           {
      TempData["ErrorMessage"] = "Attachment file cannot exceed 10MB!";
        ViewBag.UserRole = senderRoles.FirstOrDefault();
    ViewBag.IsAdmin = isAdmin;
   ViewBag.IsTeacher = isTeacher;
      return View();
          }

   var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "notifications");
        Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}_{attachmentFile.FileName}";
      var filePath = Path.Combine(uploadsFolder, uniqueFileName);

           using (var fileStream = new FileStream(filePath, FileMode.Create))
    {
       await attachmentFile.CopyToAsync(fileStream);
   }

   attachmentPath = $"/uploads/notifications/{uniqueFileName}";
       attachmentName = attachmentFile.FileName;
       }

   // Gửi thông báo dựa trên recipientType
      if (recipientType == "SpecificUsers" && !string.IsNullOrWhiteSpace(specificUserIds))
          {
       var userIdList = specificUserIds.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
     
   // Nếu là Teacher, kiểm tra các user được chọn phải là Student
       if (isTeacher && !isAdmin)
         {
         foreach (var userId in userIdList)
{
     var targetUser = await _userManager.FindByIdAsync(userId);
      if (targetUser != null)
     {
       var targetRoles = await _userManager.GetRolesAsync(targetUser);
       if (!targetRoles.Contains("Student"))
     {
     TempData["ErrorMessage"] = "Teachers can only send notifications to students!";
     ViewBag.UserRole = senderRoles.FirstOrDefault();
    ViewBag.IsAdmin = isAdmin;
      ViewBag.IsTeacher = isTeacher;
          return View();
    }
       }
           }
   }
        
       await _notificationService.SendToMultipleUsersAsync(userIdList, title, message, type, link, sender?.Id, attachmentPath, attachmentName);
            }
    else if (recipientType == "AllAdmins")
    {
        await _notificationService.SendToRoleAsync("Admin", title, message, type, link, sender?.Id, attachmentPath, attachmentName);
}
         else if (recipientType == "AllTeachers")
      {
   await _notificationService.SendToRoleAsync("Teacher", title, message, type, link, sender?.Id, attachmentPath, attachmentName);
    }
    else if (recipientType == "AllStudents")
     {
      await _notificationService.SendToRoleAsync("Student", title, message, type, link, sender?.Id, attachmentPath, attachmentName);
     }
  else if (recipientType == "Everyone")
     {
        await _notificationService.SendToRoleAsync("Admin", title, message, type, link, sender?.Id, attachmentPath, attachmentName);
  await _notificationService.SendToRoleAsync("Teacher", title, message, type, link, sender?.Id, attachmentPath, attachmentName);
      await _notificationService.SendToRoleAsync("Student", title, message, type, link, sender?.Id, attachmentPath, attachmentName);
       }

 TempData["SuccessMessage"] = "Notification sent successfully!";
  
     if (isAdmin)
  {
      return RedirectToAction("Index", "Admin");
      }
   else
      {
      return RedirectToAction("Index", "Teacher");
      }
   }
      catch (Exception ex)
    {
    _logger.LogError(ex, "Error sending notification");
        TempData["ErrorMessage"] = "An error occurred while sending the notification!";
          ViewBag.UserRole = senderRoles.FirstOrDefault();
 ViewBag.IsAdmin = isAdmin;
      ViewBag.IsTeacher = isTeacher;
return View();
       }
  }

        // GET: Notification/GetUsersByRole - API endpoint
        [HttpGet]
 [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> GetUsersByRole(string role)
        {
      var currentUser = await _userManager.GetUserAsync(User);
       var currentUserRoles = await _userManager.GetRolesAsync(currentUser!);
      
        // Nếu là Teacher, chỉ cho phép lấy danh sách Student
        if (currentUserRoles.Contains("Teacher") && !currentUserRoles.Contains("Admin") && role != "Student")
    {
         return Json(new { success = false, message = "No permission" });
            }

     var users = await _userManager.GetUsersInRoleAsync(role);
      var activeUsers = users.Where(u => u.IsActive && u.IsApproved).ToList();

       var userList = activeUsers.Select(u => new
            {
      id = u.Id,
    fullName = u.FullName,
     email = u.Email,
         userName = u.UserName
            }).OrderBy(u => u.fullName).ToList();

 return Json(new { success = true, users = userList });
      }
    }
}
