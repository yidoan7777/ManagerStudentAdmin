using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StudentManagementController : Controller
    {
      private readonly ApplicationDbContext _context;
  private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<StudentManagementController> _logger;

        public StudentManagementController(
            ApplicationDbContext context,
         UserManager<ApplicationUser> userManager,
            ILogger<StudentManagementController> logger)
        {
            _context = context;
  _userManager = userManager;
            _logger = logger;
     }

        // GET: StudentManagement/Index
        public async Task<IActionResult> Index(string searchId)
        {
            var query = _context.Students
                .Include(s => s.User)
                .Include(s => s.Class)
                .AsQueryable();

            // Tìm kiếm theo ID hoặc mã SV nếu có
            if (!string.IsNullOrEmpty(searchId))
            {
                searchId = searchId.Trim();
                // Thử tìm theo ID trước
                if (int.TryParse(searchId, out int studentId))
                {
                    query = query.Where(s => s.StudentId == studentId);
                }
                else
                {
                    // Tìm theo mã SV (không phân biệt hoa thường)
                    query = query.Where(s => s.StudentCode.Contains(searchId));
                }
            }

            var students = await query
                .OrderBy(s => s.StudentCode)
                .ToListAsync();

            // Load lớp từ lớp học đã đăng ký cho các sinh viên chưa có lớp chính thức
            var studentsWithoutClass = students.Where(s => s.Class == null).ToList();
            if (studentsWithoutClass.Any())
            {
                var studentIds = studentsWithoutClass.Select(s => s.StudentId).ToList();
                var registeredClasses = await _context.CourseRegistrations
                    .Include(cr => cr.CourseClass)
                        .ThenInclude(cc => cc!.Class)
                    .Where(cr => studentIds.Contains(cr.StudentId) && cr.Status == "Đã duyệt")
                    .GroupBy(cr => cr.StudentId)
                    .Select(g => new { StudentId = g.Key, ClassName = g.First().CourseClass!.Class!.ClassName })
                    .ToListAsync();

                foreach (var regClass in registeredClasses)
                {
                    ViewData[$"RegisteredClass_{regClass.StudentId}"] = regClass.ClassName;
                }
            }

            ViewBag.SearchId = searchId;
            return View(students);
        }

        // GET: StudentManagement/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var student = await _context.Students
 .Include(s => s.User)
            .Include(s => s.Class)
 .Include(s => s.Grades)
        .ThenInclude(g => g.CourseClass)
          .ThenInclude(cc => cc!.Course)
         .FirstOrDefaultAsync(s => s.StudentId == id);

  if (student == null) return NotFound();

            // Nếu chưa có lớp chính thức, lấy lớp từ lớp học đã đăng ký
            if (student.Class == null)
            {
                var registeredClass = await _context.CourseRegistrations
                    .Include(cr => cr.CourseClass)
                        .ThenInclude(cc => cc!.Class)
                    .Where(cr => cr.StudentId == student.StudentId && cr.Status == "Đã duyệt")
                    .Select(cr => cr.CourseClass!.Class)
                    .FirstOrDefaultAsync();
                
                if (registeredClass != null)
                {
                    ViewBag.RegisteredClassName = registeredClass.ClassName;
                }
            }

  return View(student);
        }

// GET: StudentManagement/Create
    public async Task<IActionResult> Create()
        {
            await LoadViewBagData();
            return View();
      }

        // Helper method để generate mã SV theo format BD0001 (4 chữ số)
        private async Task<string> GenerateStudentCodeAsync()
        {
            // Lấy mã SV lớn nhất hiện có (bắt đầu bằng BD)
            var lastStudent = await _context.Students
                .Where(s => s.StudentCode.StartsWith("BD"))
                .OrderByDescending(s => s.StudentCode)
                .FirstOrDefaultAsync();

            int nextNumber = 1;
            if (lastStudent != null)
            {
                // Lấy số từ mã SV (VD: BD0001 -> 1, BD0002 -> 2)
                var codeNumber = lastStudent.StudentCode.Substring(2);
                if (int.TryParse(codeNumber, out int lastNumber))
                {
                    nextNumber = lastNumber + 1;
                }
            }

            return $"BD{nextNumber:D4}";
        }

  // POST: StudentManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
  public async Task<IActionResult> Create(Student student, string email, string password, string fullName, string phoneNumber)
        {
            if (ModelState.IsValid)
            {
                // Tự động generate mã SV nếu không nhập
                if (string.IsNullOrWhiteSpace(student.StudentCode))
                {
                    student.StudentCode = await GenerateStudentCodeAsync();
                }

          // Kiểm tra mã sinh viên trùng
        if (await _context.Students.AnyAsync(s => s.StudentCode == student.StudentCode))
{
        ModelState.AddModelError("StudentCode", "Student code already exists");
  await LoadViewBagData();
                 return View(student);
         }

  // Kiểm tra email trùng
         if (await _userManager.FindByEmailAsync(email) != null)
     {
   ModelState.AddModelError("", "Email is already in use");
   await LoadViewBagData();
             return View(student);
                }

                // Tạo ApplicationUser
         var user = new ApplicationUser
      {
    UserName = email,
  Email = email,
          EmailConfirmed = true,
        FullName = fullName,
       PhoneNumber = phoneNumber,
     DateOfBirth = student.DateOfBirth,
     IsActive = true,
        IsApproved = true,
      CreatedDate = DateTime.Now
       };

          var result = await _userManager.CreateAsync(user, password);

     if (result.Succeeded)
  {
       // Gán role Student
          await _userManager.AddToRoleAsync(user, "Student");

             // Tạo Student record
          student.UserId = user.Id;
  _context.Students.Add(student);
            await _context.SaveChangesAsync();

         // Tạo Grade records cho các môn học của lớp
  if (student.ClassId.HasValue)
      {
       var courseClasses = await _context.CourseClasses
         .Where(cc => cc.ClassId == student.ClassId && cc.IsActive)
        .ToListAsync();

       foreach (var courseClass in courseClasses)
           {
        var grade = new Grade
      {
  StudentId = student.StudentId,
    CourseClassId = courseClass.CourseClassId
 };
         _context.Grades.Add(grade);
         }
      await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = $"Student {student.StudentCode} has been added successfully!";
      return RedirectToAction(nameof(Index));
     }
      else
            {
               foreach (var error in result.Errors)
   {
    ModelState.AddModelError("", error.Description);
            }
   }
      }

     await LoadViewBagData();
  return View(student);
        }

        // GET: StudentManagement/Edit/5
        public async Task<IActionResult> Edit(int? id)
     {
            if (id == null) return NotFound();

     var student = await _context.Students
      .Include(s => s.User)
   .FirstOrDefaultAsync(s => s.StudentId == id);

            if (student == null) return NotFound();

  await LoadViewBagData();
        ViewBag.Student = student;
            return View(student);
        }

        // POST: StudentManagement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
   public async Task<IActionResult> Edit(int id, Student student, string fullName, string phoneNumber)
        {
  if (id != student.StudentId) return NotFound();

            if (ModelState.IsValid)
            {
    try
          {
         // Kiểm tra mã sinh viên trùng (trừ chính nó)
 if (await _context.Students.AnyAsync(s => s.StudentCode == student.StudentCode && s.StudentId != id))
        {
             ModelState.AddModelError("StudentCode", "Student code already exists");
           await LoadViewBagData();
        return View(student);
          }

         // Cập nhật Student
        _context.Update(student);

           // Cập nhật User info
 var user = await _userManager.FindByIdAsync(student.UserId);
            if (user != null)
        {
           user.FullName = fullName;
    user.PhoneNumber = phoneNumber;
    user.DateOfBirth = student.DateOfBirth;
             await _userManager.UpdateAsync(user);
  }

          await _context.SaveChangesAsync();

   TempData["SuccessMessage"] = $"Student {student.StudentCode} has been updated successfully!";
                    return RedirectToAction(nameof(Index));
             }
catch (DbUpdateConcurrencyException)
   {
        if (!await StudentExists(student.StudentId))
   return NotFound();
       throw;
          }
      }

          await LoadViewBagData();
     return View(student);
        }

// POST: StudentManagement/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
        var student = await _context.Students
                .Include(s => s.User)
                .Include(s => s.Grades)
                .FirstOrDefaultAsync(s => s.StudentId == id);

  if (student == null)
      return Json(new { success = false, message = "Student not found" });

          try
         {
    // Xóa user account
       if (student.User != null)
         {
await _userManager.DeleteAsync(student.User);
      }

         // Student và Grades sẽ tự động xóa do cascade delete

    return Json(new
  {
     success = true,
            message = $"Student {student.StudentCode} has been deleted successfully!"
        });
          }
          catch (Exception ex)
        {
          _logger.LogError(ex, "Error deleting student");
           return Json(new
          {
    success = false,
         message = "An error occurred while deleting the student"
      });
     }
        }

        // POST: StudentManagement/ResetPassword/5
        [HttpPost]
        [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
     var student = await _context.Students
  .Include(s => s.User)
   .FirstOrDefaultAsync(s => s.StudentId == id);

            if (student?.User == null)
        return Json(new { success = false, message = "Student not found" });

  try
            {
       var token = await _userManager.GeneratePasswordResetTokenAsync(student.User);
      var result = await _userManager.ResetPasswordAsync(student.User, token, newPassword);

      if (result.Succeeded)
  {
              return Json(new
         {
            success = true,
       message = $"Password has been reset for student {student.StudentCode}"
   });
 }
    else
  {
        return Json(new
{
                success = false,
         message = string.Join(", ", result.Errors.Select(e => e.Description))
  });
            }
      }
            catch (Exception ex)
            {
_logger.LogError(ex, "Error resetting password");
    return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
 }

        private async Task LoadViewBagData()
        {
        ViewBag.Classes = await _context.Classes
   .Where(c => c.IsActive)
  .OrderBy(c => c.ClassName)
             .ToListAsync();
        }

        private async Task<bool> StudentExists(int id)
  {
       return await _context.Students.AnyAsync(s => s.StudentId == id);
        }
    }
}
