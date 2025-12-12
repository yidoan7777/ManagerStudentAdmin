using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TeacherManagementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<TeacherManagementController> _logger;

      public TeacherManagementController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
      ILogger<TeacherManagementController> logger)
  {
            _context = context;
  _userManager = userManager;
         _logger = logger;
  }

        // GET: TeacherManagement/Index
        public async Task<IActionResult> Index(string searchId)
        {
            var query = _context.Teachers
                .Include(t => t.User)
                .Include(t => t.Classes)
                .Include(t => t.CourseClasses)
                .AsQueryable();

            // Tìm kiếm theo ID nếu có
            if (!string.IsNullOrEmpty(searchId))
            {
                if (int.TryParse(searchId, out int teacherId))
                {
                    query = query.Where(t => t.TeacherId == teacherId);
                }
            }

            var teachers = await query
                .OrderBy(t => t.TeacherCode)
                .ToListAsync();

            ViewBag.SearchId = searchId;
            return View(teachers);
        }

        // GET: TeacherManagement/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

  var teacher = await _context.Teachers
      .Include(t => t.User)
.Include(t => t.Classes)
                .Include(t => t.CourseClasses)
 .ThenInclude(cc => cc.Course)
           .Include(t => t.CourseClasses)
   .ThenInclude(cc => cc.Class)
  .Include(t => t.CourseClasses)
               .ThenInclude(cc => cc.Semester)
        .FirstOrDefaultAsync(t => t.TeacherId == id);

            if (teacher == null) return NotFound();

            return View(teacher);
        }

        // GET: TeacherManagement/Create
  public IActionResult Create()
    {
            return View();
    }

        // POST: TeacherManagement/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Teacher teacher, string email, string password, string fullName, string phoneNumber)
        {
 if (ModelState.IsValid)
    {
       // Kiểm tra mã giảng viên trùng
                if (await _context.Teachers.AnyAsync(t => t.TeacherCode == teacher.TeacherCode))
        {
     ModelState.AddModelError("TeacherCode", "Teacher code already exists");
        return View(teacher);
        }

     // Kiểm tra email trùng
    if (await _userManager.FindByEmailAsync(email) != null)
        {
       ModelState.AddModelError("", "Email is already in use");
              return View(teacher);
      }

           // Tạo ApplicationUser
          var user = new ApplicationUser
   {
          UserName = email,
            Email = email,
     EmailConfirmed = true,
         FullName = fullName,
          PhoneNumber = phoneNumber,
       IsActive = true,
    IsApproved = true,
  CreatedDate = DateTime.Now
     };

       var result = await _userManager.CreateAsync(user, password);

        if (result.Succeeded)
      {
          // Gán role Teacher
      await _userManager.AddToRoleAsync(user, "Teacher");

        // Tạo Teacher record
         teacher.UserId = user.Id;
         _context.Teachers.Add(teacher);
  await _context.SaveChangesAsync();

  TempData["SuccessMessage"] = $"Teacher {teacher.TeacherCode} has been added successfully!";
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

  return View(teacher);
        }

        // GET: TeacherManagement/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
     if (id == null) return NotFound();

    var teacher = await _context.Teachers
    .Include(t => t.User)
 .FirstOrDefaultAsync(t => t.TeacherId == id);

    if (teacher == null) return NotFound();

      ViewBag.Teacher = teacher;
            return View(teacher);
        }

      // POST: TeacherManagement/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Teacher teacher, string fullName, string phoneNumber)
        {
            if (id != teacher.TeacherId) return NotFound();

            if (ModelState.IsValid)
            {
       try
                {
      // Kiểm tra mã giảng viên trùng (trừ chính nó)
  if (await _context.Teachers.AnyAsync(t => t.TeacherCode == teacher.TeacherCode && t.TeacherId != id))
        {
   ModelState.AddModelError("TeacherCode", "Mã giảng viên đã tồn tại");
    ViewBag.Teacher = teacher;
    return View(teacher);
   }

          // Cập nhật Teacher
           _context.Update(teacher);

     // Cập nhật User info
           var user = await _userManager.FindByIdAsync(teacher.UserId);
        if (user != null)
   {
        user.FullName = fullName;
             user.PhoneNumber = phoneNumber;
     await _userManager.UpdateAsync(user);
      }

             await _context.SaveChangesAsync();

         TempData["SuccessMessage"] = $"Teacher {teacher.TeacherCode} has been updated successfully!";
          return RedirectToAction(nameof(Index));
    }
        catch (DbUpdateConcurrencyException)
{
                    if (!await TeacherExists(teacher.TeacherId))
     return NotFound();
        throw;
         }
            }

            ViewBag.Teacher = teacher;
 return View(teacher);
     }

   // POST: TeacherManagement/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
    var teacher = await _context.Teachers
  .Include(t => t.User)
            .Include(t => t.CourseClasses)
                .Include(t => t.Classes)
    .FirstOrDefaultAsync(t => t.TeacherId == id);

            if (teacher == null)
return Json(new { success = false, message = "Teacher not found" });

            // Kiểm tra có lớp môn học đang dạy không
       if (teacher.CourseClasses != null && teacher.CourseClasses.Any(cc => cc.IsActive))
          {
    return Json(new
         {
      success = false,
             message = $"Cannot delete teacher {teacher.TeacherCode} because they are currently teaching classes"
    });
            }

   try
        {
              // Xóa user account
         if (teacher.User != null)
        {
              await _userManager.DeleteAsync(teacher.User);
            }

                // Teacher sẽ tự động xóa do cascade delete

 return Json(new
                {
  success = true,
           message = $"Teacher {teacher.TeacherCode} has been deleted successfully!"
              });
            }
          catch (Exception ex)
      {
      _logger.LogError(ex, "Error deleting teacher");
       return Json(new
           {
      success = false,
        message = "An error occurred while deleting the teacher"
 });
        }
        }

   // POST: TeacherManagement/ResetPassword/5
    [HttpPost]
      [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
        var teacher = await _context.Teachers
    .Include(t => t.User)
  .FirstOrDefaultAsync(t => t.TeacherId == id);

      if (teacher?.User == null)
       return Json(new { success = false, message = "Teacher not found" });

    try
       {
                var token = await _userManager.GeneratePasswordResetTokenAsync(teacher.User);
      var result = await _userManager.ResetPasswordAsync(teacher.User, token, newPassword);

         if (result.Succeeded)
        {
         return Json(new
{
 success = true,
     message = $"Password has been reset for teacher {teacher.TeacherCode}"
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

        private async Task<bool> TeacherExists(int id)
 {
       return await _context.Teachers.AnyAsync(t => t.TeacherId == id);
        }
    }
}
