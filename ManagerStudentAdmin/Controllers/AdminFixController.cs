using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Controllers
{
    /// <summary>
    /// Controller tạm thời để fix data - Tạo Student/Teacher record cho user cũ
    /// </summary>
    [Authorize(Roles = "Admin")]
  public class AdminFixController : Controller
    {
        private readonly ApplicationDbContext _context;
  private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AdminFixController> _logger;

        public AdminFixController(
            ApplicationDbContext context,
       UserManager<ApplicationUser> userManager,
         ILogger<AdminFixController> logger)
   {
  _context = context;
            _userManager = userManager;
_logger = logger;
        }

 // GET: AdminFix/FixMissingRecords
public async Task<IActionResult> FixMissingRecords()
        {
  try
      {
      int fixedCount = 0;

      // Lấy tất cả user có role Student nhưng chưa có record trong bảng Students
           var studentsInRole = await _userManager.GetUsersInRoleAsync("Student");
          var existingStudentUserIds = await _context.Students.Select(s => s.UserId).ToListAsync();
       var missingStudents = studentsInRole.Where(u => !existingStudentUserIds.Contains(u.Id)).ToList();

         // Generate mã SV theo format BD0001 (4 chữ số)
        var lastStudent = await _context.Students
            .Where(s => s.StudentCode.StartsWith("BD"))
            .OrderByDescending(s => s.StudentCode)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastStudent != null)
        {
            var codeNumber = lastStudent.StudentCode.Substring(2);
            if (int.TryParse(codeNumber, out int lastNumber))
            {
                nextNumber = lastNumber + 1;
            }
        }

         foreach (var user in missingStudents)
  {
         var student = new Student
     {
      UserId = user.Id,
      StudentCode = $"BD{nextNumber:D4}", // Format BD0001
 DateOfBirth = user.DateOfBirth,
             Gender = "Chưa xác định",
        Status = user.IsApproved ? "Active" : "Pending Approval",
    EnrollmentDate = user.CreatedDate
        };
       _context.Students.Add(student);
              nextNumber++;
  _logger.LogInformation($"Created Student record for {user.Email}");
      }

          // Lấy tất cả user có role Teacher nhưng chưa có record trong bảng Teachers
 var teachersInRole = await _userManager.GetUsersInRoleAsync("Teacher");
    var existingTeacherUserIds = await _context.Teachers.Select(t => t.UserId).ToListAsync();
        var missingTeachers = teachersInRole.Where(u => !existingTeacherUserIds.Contains(u.Id)).ToList();

    foreach (var user in missingTeachers)
       {
       var teacher = new Teacher
         {
    UserId = user.Id,
                   TeacherCode = $"GV{DateTime.Now:yyyyMMddHHmmss}{fixedCount}", // Unique code
            Status = user.IsApproved ? "Active" : "Pending Approval",
   HireDate = user.CreatedDate
  };
       _context.Teachers.Add(teacher);
     fixedCount++;
    _logger.LogInformation($"Created Teacher record for {user.Email}");
           
       await Task.Delay(10);
         }

                if (fixedCount > 0)
     {
        await _context.SaveChangesAsync();
       TempData["SuccessMessage"] = $"Successfully fixed {fixedCount} missing records!";
       }
         else
            {
      TempData["InfoMessage"] = "No records need to be fixed!";
            }

       return RedirectToAction("Index", "Admin");
            }
            catch (Exception ex)
            {
    _logger.LogError(ex, "Error fixing missing records");
       TempData["ErrorMessage"] = "An error occurred while fixing data!";
        return RedirectToAction("Index", "Admin");
            }
        }

        // POST: AdminFix/FixInvalidTeachers
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> FixInvalidTeachers()
        {
            try
            {
                int fixedClasses = 0;
                int fixedCourseClasses = 0;
                int deletedTeachers = 0;

                // Bước 1: Set TeacherId = NULL cho các Classes có TeacherId = 1 hoặc 2
                var classesWithInvalidTeacher = await _context.Classes
                    .Where(c => c.TeacherId.HasValue && (c.TeacherId.Value == 1 || c.TeacherId.Value == 2))
                    .ToListAsync();

                foreach (var cls in classesWithInvalidTeacher)
                {
                    cls.TeacherId = null;
                    fixedClasses++;
                    _logger.LogInformation($"Set TeacherId = NULL for Class {cls.ClassId} ({cls.ClassName})");
                }

                // Bước 2: Vô hiệu hóa các CourseClasses có TeacherId = 1 hoặc 2
                // Vì TeacherId là Required và có foreign key, không thể set 0 hoặc NULL
                // Thay vào đó, set IsActive = false để vô hiệu hóa
                var courseClassesWithInvalidTeacher = await _context.CourseClasses
                    .Where(cc => cc.TeacherId > 0 && (cc.TeacherId == 1 || cc.TeacherId == 2))
                    .ToListAsync();

                foreach (var cc in courseClassesWithInvalidTeacher)
                {
                    cc.IsActive = false; // Vô hiệu hóa thay vì set TeacherId = 0
                    fixedCourseClasses++;
                    _logger.LogInformation($"Disabled CourseClass {cc.CourseClassId} with invalid TeacherId {cc.TeacherId}");
                }

                // Bước 3: Xóa các Teachers có ID = 1 hoặc 2 nếu chúng không hợp lệ (không có UserId hoặc UserId null/empty)
                var invalidTeachers = await _context.Teachers
                    .Where(t => (t.TeacherId == 1 || t.TeacherId == 2) && 
                               (t.UserId == null || string.IsNullOrEmpty(t.UserId)))
                    .ToListAsync();

                foreach (var teacher in invalidTeachers)
                {
                    _context.Teachers.Remove(teacher);
                    deletedTeachers++;
                    _logger.LogInformation($"Deleted invalid Teacher {teacher.TeacherId} ({teacher.TeacherCode})");
                }

                if (fixedClasses > 0 || fixedCourseClasses > 0 || deletedTeachers > 0)
                {
                    await _context.SaveChangesAsync();
                    var message = $"Đã sửa dữ liệu thành công! " +
                        $"Đã set NULL cho {fixedClasses} lớp, " +
                        $"vô hiệu hóa {fixedCourseClasses} lớp môn học, " +
                        $"và xóa {deletedTeachers} giáo viên không hợp lệ.";
                    TempData["SuccessMessage"] = message;
                    
                    // Luôn trả về JSON vì action này chỉ được gọi từ AJAX
                    return Json(new { success = true, message = message });
                }
                else
                {
                    var message = "Không có dữ liệu nào cần sửa!";
                    TempData["InfoMessage"] = message;
                    
                    // Luôn trả về JSON vì action này chỉ được gọi từ AJAX
                    return Json(new { success = true, message = message });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fixing invalid teachers");
                var errorMessage = $"Đã xảy ra lỗi khi sửa dữ liệu: {ex.Message}";
                TempData["ErrorMessage"] = errorMessage;
                
                // Luôn trả về JSON vì action này chỉ được gọi từ AJAX
                return Json(new { success = false, message = errorMessage });
            }
        }
    }
}
