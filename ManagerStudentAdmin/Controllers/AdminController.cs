using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.Services;

namespace ManagerStudentAdmin.Controllers
{
    /// <summary>
    /// Controller cho Admin - Dashboard và thống kê
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AdminController> _logger;
        private readonly INotificationService _notificationService;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<AdminController> logger,
            INotificationService notificationService)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
            _notificationService = notificationService;
        }

        // GET: Admin/Index - Dashboard
        public async Task<IActionResult> Index()
        {
            var statistics = new
            {
                TotalStudents = await _context.Students.CountAsync(),
                TotalTeachers = await _context.Teachers.CountAsync(),
                TotalClasses = await _context.Classes.CountAsync(),
                TotalCourses = await _context.Courses.CountAsync(),
                // Hiện chưa có bảng Department, tạm thời trả về 0 để tránh lỗi runtime
                TotalDepartments = 0,
                ActiveSemester = await _context.Semesters
                    .Where(s => s.IsActive)
                    .FirstOrDefaultAsync(),
                PendingUsers = await _userManager.Users.CountAsync(u => !u.IsApproved)
            };

            ViewBag.Statistics = statistics;
            return View();
        }

        // GET: Admin/PendingUsers - Danh sách tài khoản chờ duyệt
        public async Task<IActionResult> PendingUsers()
        {
            var pendingUsers = await _userManager.Users
                .Where(u => !u.IsApproved)
                .OrderBy(u => u.CreatedDate)
                .ToListAsync();

            // Lấy roles cho từng user
            var userWithRoles = new List<(ApplicationUser User, IList<string> Roles)>();
            foreach (var user in pendingUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userWithRoles.Add((user, roles));
            }

            return View(userWithRoles);
        }

        // POST: Admin/ApproveUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            user.IsApproved = true;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                // Gửi thông báo cho user
                await _notificationService.SendNotificationAsync(
                    user.Id,
                    "Account Approved",
                    $"Congratulations! Your account has been approved by the administrator. You can now log in and use the system.",
                    "Success",
                    "/Account/Login"
                );

                TempData["SuccessMessage"] = $"Account {user.FullName} ({user.Email}) has been approved";
                _logger.LogInformation($"Admin approved user {user.Email}");
            }
            else
            {
                TempData["ErrorMessage"] = "An error occurred while approving the account.";
            }

            return RedirectToAction(nameof(PendingUsers));
        }

        // POST: Admin/RejectUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            var result = await _userManager.DeleteAsync(user);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = $"Account {user.FullName} ({user.Email}) has been rejected and deleted";
                _logger.LogInformation($"Admin rejected user {user.Email}");
            }
            else
            {
                TempData["ErrorMessage"] = "An error occurred while rejecting the account.";
            }

            return RedirectToAction(nameof(PendingUsers));
        }

        // GET: Admin/AllUsers - Danh sách tất cả tài khoản
        public async Task<IActionResult> AllUsers()
        {
            var allUsers = await _userManager.Users
                .OrderByDescending(u => u.CreatedDate)
                .ToListAsync();

            var userWithRoles = new List<(ApplicationUser User, IList<string> Roles)>();
            foreach (var user in allUsers)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userWithRoles.Add((user, roles));
            }

            return View(userWithRoles);
        }

        // POST: Admin/ToggleUserStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            user.IsActive = !user.IsActive;
            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                var status = user.IsActive ? "kích hoạt" : "vô hiệu hóa";
                TempData["SuccessMessage"] = $"Đã {status} tài khoản {user.FullName}";
            }
            else
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra.";
            }

            return RedirectToAction(nameof(AllUsers));
        }

        // POST: Admin/DeleteUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return Json(new { success = false, message = "Không tìm thấy tài khoản." });
            }

            // Không cho phép xóa tài khoản Admin
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains("Admin"))
            {
                return Json(new { success = false, message = "Không thể xóa tài khoản Admin." });
            }

            try
            {
                // Kiểm tra loại tài khoản và xóa dữ liệu liên quan
                if (roles.Contains("Teacher"))
                {
                    var teacher = await _context.Teachers
                        .Include(t => t.CourseClasses)
                        .FirstOrDefaultAsync(t => t.UserId == userId);

                    if (teacher != null)
                    {
                        // Kiểm tra có lớp môn học đang dạy không
                        if (teacher.CourseClasses != null && teacher.CourseClasses.Any(cc => cc.IsActive))
                        {
                            return Json(new {
                                success = false,
                                message = $"Không thể xóa giảng viên {user.FullName} vì đang có lớp môn học đang dạy."
                            });
                        }
                    }
                }
                else if (roles.Contains("Student"))
                {
                    var student = await _context.Students
                        .FirstOrDefaultAsync(s => s.UserId == userId);

                    // Student và dữ liệu liên quan sẽ tự động xóa do cascade delete
                }

                // XÓA HOẶC SET NULL CHO NOTIFICATIONS TRƯỚC KHI XÓA USER
                // Cách 1: Set SenderUserId = null cho các notifications đã gửi
                var sentNotifications = await _context.Notifications
                    .Where(n => n.SenderUserId == userId)
                    .ToListAsync();

                foreach (var notification in sentNotifications)
                {
                    notification.SenderUserId = null;
                }

                // Xóa notifications mà user này nhận được
                var receivedNotifications = await _context.Notifications
                    .Where(n => n.UserId == userId)
                    .ToListAsync();

                _context.Notifications.RemoveRange(receivedNotifications);

                await _context.SaveChangesAsync();

                // Xóa user account (sẽ cascade delete Student/Teacher record)
                var result = await _userManager.DeleteAsync(user);

                if (result.Succeeded)
                {
                    _logger.LogInformation($"Admin deleted user {user.Email}");
                    return Json(new {
                        success = true,
                        message = $"Đã xóa tài khoản {user.FullName} thành công!"
                    });
                }
                else
                {
                    return Json(new {
                        success = false,
                        message = string.Join(", ", result.Errors.Select(e => e.Description))
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user");
                return Json(new {
                    success = false,
                    message = "Có lỗi xảy ra khi xóa tài khoản."
                });
            }
        }

        // GET: Admin/DeleteTeacherByEmail - Xóa teacher theo email (one-time use)
        [HttpGet]
        public async Task<IActionResult> DeleteTeacherByEmail(string email = "teacher@studentmanager.com")
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(email);
                if (user == null)
                {
                    return Content($"Không tìm thấy tài khoản với email {email}.", "text/plain");
                }

                // Kiểm tra có phải là Teacher không
                var roles = await _userManager.GetRolesAsync(user);
                if (!roles.Contains("Teacher"))
                {
                    return Content($"Tài khoản {email} không phải là Teacher.", "text/plain");
                }

                // Kiểm tra loại tài khoản và xóa dữ liệu liên quan
                var teacher = await _context.Teachers
                    .Include(t => t.CourseClasses)
                    .FirstOrDefaultAsync(t => t.UserId == user.Id);

                if (teacher != null)
                {
                    // Kiểm tra có lớp môn học đang dạy không
                    if (teacher.CourseClasses != null && teacher.CourseClasses.Any(cc => cc.IsActive))
                    {
                        return Content($"Không thể xóa giảng viên {user.FullName} vì đang có lớp môn học đang dạy.", "text/plain");
                    }
                }

                // XÓA HOẶC SET NULL CHO NOTIFICATIONS TRƯỚC KHI XÓA USER
                var sentNotifications = await _context.Notifications
                    .Where(n => n.SenderUserId == user.Id)
                    .ToListAsync();

                foreach (var notification in sentNotifications)
                {
                    notification.SenderUserId = null;
                }

                // Xóa notifications mà user này nhận được
                var receivedNotifications = await _context.Notifications
                    .Where(n => n.UserId == user.Id)
                    .ToListAsync();

                _context.Notifications.RemoveRange(receivedNotifications);

                await _context.SaveChangesAsync();

                // Xóa user account (sẽ cascade delete Teacher record)
                var result = await _userManager.DeleteAsync(user);

                if (result.Succeeded)
                {
                    _logger.LogInformation($"Admin deleted teacher with email {email}");
                    return Content($"Đã xóa tài khoản teacher {email} thành công!", "text/plain");
                }
                else
                {
                    return Content($"Lỗi khi xóa: {string.Join(", ", result.Errors.Select(e => e.Description))}", "text/plain");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting teacher by email");
                return Content($"Có lỗi xảy ra khi xóa tài khoản: {ex.Message}", "text/plain");
            }
        }

        // GET: Admin/CourseRegistrations - Danh sách đăng ký môn học chờ duyệt
        public async Task<IActionResult> CourseRegistrations(string status = "Đang chờ")
        {
            var registrationsQuery = _context.CourseRegistrations
                .Include(cr => cr.Student)
                .ThenInclude(s => s!.User)
                .Include(cr => cr.Student)
                .ThenInclude(s => s!.Class)
                .Include(cr => cr.CourseClass)
                .ThenInclude(cc => cc!.Course)
                .Include(cr => cr.CourseClass)
                .ThenInclude(cc => cc!.Semester)
                .Include(cr => cr.CourseClass)
                .ThenInclude(cc => cc!.Teacher)
                .ThenInclude(t => t!.User)
                .Include(cr => cr.Approver)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                registrationsQuery = registrationsQuery.Where(cr => cr.Status == status);
            }

            var registrations = await registrationsQuery
                .OrderByDescending(cr => cr.RegistrationDate)
                .ToListAsync();

            ViewBag.SelectedStatus = status;
            ViewBag.PendingCount = await _context.CourseRegistrations.CountAsync(cr => cr.Status == "Đang chờ");
            ViewBag.ApprovedCount = await _context.CourseRegistrations.CountAsync(cr => cr.Status == "Đã duyệt");
            ViewBag.RejectedCount = await _context.CourseRegistrations.CountAsync(cr => cr.Status == "Từ chối");

            return View(registrations);
        }

        // POST: Admin/ApproveCourseRegistration
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCourseRegistration(int id)
        {
            var registration = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .ThenInclude(s => s!.User)
                .Include(cr => cr.CourseClass)
                .ThenInclude(cc => cc!.Course)
                .FirstOrDefaultAsync(cr => cr.RegistrationId == id);

            if (registration == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đăng ký này." });
            }

            if (registration.Status != "Đang chờ")
            {
                return Json(new { success = false, message = "Đăng ký này đã được xử lý." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            registration.Status = "Đã duyệt";
            registration.ApprovedDate = DateTime.Now;
            registration.ApprovedBy = currentUser?.Id;

            try
            {
                _context.Update(registration);
                await _context.SaveChangesAsync();

                // Gửi thông báo cho sinh viên
                if (registration.Student?.User != null)
                {
                    await _notificationService.SendNotificationAsync(
                        registration.Student.UserId,
                        "Đăng ký môn học đã được duyệt",
                        $"Đăng ký môn học {registration.CourseClass?.Course?.CourseName} của bạn đã được phê duyệt.",
                        "Success",
                        "/Student/MyRegistrations"
                    );
                }

                return Json(new { success = true, message = "Đã duyệt đăng ký môn học." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error approving course registration");
                return Json(new { success = false, message = "Có lỗi xảy ra khi duyệt đăng ký." });
            }
        }

        // POST: Admin/RejectCourseRegistration
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCourseRegistration(int id, string notes)
        {
            var registration = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                .ThenInclude(s => s!.User)
                .Include(cr => cr.CourseClass)
                .ThenInclude(cc => cc!.Course)
                .FirstOrDefaultAsync(cr => cr.RegistrationId == id);

            if (registration == null)
            {
                return Json(new { success = false, message = "Không tìm thấy đăng ký này." });
            }

            if (registration.Status != "Đang chờ")
            {
                return Json(new { success = false, message = "Đăng ký này đã được xử lý." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            registration.Status = "Từ chối";
            registration.ApprovedDate = DateTime.Now;
            registration.ApprovedBy = currentUser?.Id;
            registration.Notes = notes;

            try
            {
                _context.Update(registration);
                await _context.SaveChangesAsync();

                // Gửi thông báo cho sinh viên
                if (registration.Student?.User != null)
                {
                    await _notificationService.SendNotificationAsync(
                        registration.Student.UserId,
                        "Đăng ký môn học bị từ chối",
                        $"Đăng ký môn học {registration.CourseClass?.Course?.CourseName} của bạn đã bị từ chối. Lý do: {notes}",
                        "Warning",
                        "/Student/MyRegistrations"
                    );
                }

                return Json(new { success = true, message = "Đã từ chối đăng ký môn học." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error rejecting course registration");
                return Json(new { success = false, message = "Có lỗi xảy ra khi từ chối đăng ký." });
            }
        }

        // GET: Admin/MyProfile - Hồ sơ cá nhân
        public async Task<IActionResult> MyProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            
            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        // POST: Admin/CleanupInvalidTeachers - Xóa các teacher không hợp lệ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CleanupInvalidTeachers()
        {
            try
            {
                _logger.LogInformation("Starting cleanup of invalid teachers...");

                // Tìm tất cả các teacher không hợp lệ (không có User hoặc UserId null/empty)
                // Bao gồm cả teacher ID 1 và 2 nếu chúng không hợp lệ
                var invalidTeachers = await _context.Teachers
                    .Include(t => t.User)
                    .Where(t => t.UserId == null || t.UserId == "" || t.User == null)
                    .ToListAsync();

                _logger.LogInformation($"Found {invalidTeachers.Count} invalid teachers to delete");

                if (!invalidTeachers.Any())
                {
                    TempData["InfoMessage"] = "Không tìm thấy giáo viên không hợp lệ nào để xóa.";
                    return Json(new { 
                        success = true, 
                        message = "Không có giáo viên không hợp lệ nào để xóa."
                    });
                }

                // Set TeacherId = NULL cho các Classes đang tham chiếu đến teacher không hợp lệ
                var invalidTeacherIds = invalidTeachers.Select(t => t.TeacherId).ToList();
                
                var classesToUpdate = await _context.Classes
                    .Where(c => c.TeacherId.HasValue && invalidTeacherIds.Contains(c.TeacherId.Value))
                    .ToListAsync();

                foreach (var classToUpdate in classesToUpdate)
                {
                    _logger.LogInformation($"Setting TeacherId = NULL for Class {classToUpdate.ClassId} ({classToUpdate.ClassName})");
                    classToUpdate.TeacherId = null;
                }

                // Set TeacherId = NULL cho các CourseClasses đang tham chiếu đến teacher không hợp lệ
                var courseClassesToUpdate = await _context.CourseClasses
                    .Where(cc => cc.TeacherId.HasValue && invalidTeacherIds.Contains(cc.TeacherId.Value))
                    .ToListAsync();

                foreach (var courseClassToUpdate in courseClassesToUpdate)
                {
                    _logger.LogInformation($"Setting TeacherId = NULL for CourseClass {courseClassToUpdate.CourseClassId} (Course: {courseClassToUpdate.CourseId}, Class: {courseClassToUpdate.ClassId})");
                    courseClassToUpdate.TeacherId = null;
                }

                // Lưu các thay đổi trước khi xóa teacher
                if (classesToUpdate.Any() || courseClassesToUpdate.Any())
                {
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Updated {classesToUpdate.Count} Classes and {courseClassesToUpdate.Count} CourseClasses");
                }

                // Xóa các teacher không hợp lệ
                foreach (var teacher in invalidTeachers)
                {
                    _logger.LogInformation($"Deleting invalid teacher: TeacherId={teacher.TeacherId}, TeacherCode={teacher.TeacherCode}, UserId={teacher.UserId}");
                    _context.Teachers.Remove(teacher);
                }

                await _context.SaveChangesAsync();
                _logger.LogInformation($"Successfully deleted {invalidTeachers.Count} invalid teachers");

                var message = $"Đã xóa {invalidTeachers.Count} giáo viên không hợp lệ khỏi hệ thống";
                if (courseClassesToUpdate.Any())
                {
                    message += $" và cập nhật {courseClassesToUpdate.Count} lớp môn học liên quan";
                }
                message += " (bao gồm teacher ID 1 và 2 nếu có).";

                TempData["SuccessMessage"] = message;
                
                return Json(new { 
                    success = true, 
                    message = message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up invalid teachers");
                return Json(new { 
                    success = false, 
                    message = $"Đã xảy ra lỗi khi xóa giáo viên không hợp lệ: {ex.Message}" 
                });
            }
        }
    }
}
