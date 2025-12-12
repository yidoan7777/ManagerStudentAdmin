using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Controllers
{
 [Authorize(Roles = "Admin")]
    public class CourseController : Controller
    {
      private readonly ApplicationDbContext _context;
        private readonly ILogger<CourseController> _logger;

     public CourseController(ApplicationDbContext context, ILogger<CourseController> logger)
        {
_context = context;
        _logger = logger;
        }

        // GET: Course
public async Task<IActionResult> Index()
        {
    // Bỏ Include Department vì Course không còn DepartmentId
    var courses = await _context.Courses
        .OrderBy(c => c.CourseCode)
        .ToListAsync();

    return View(courses);
  }

  // GET: Course/Create
public async Task<IActionResult> Create()
        {
      return View();
  }

   // POST: Course/Create
        [HttpPost]
  [ValidateAntiForgeryToken]
public async Task<IActionResult> Create(Course course)
        {
     if (ModelState.IsValid)
   {
    // Kiểm tra mã môn học đã tồn tại chưa
    if (await _context.Courses.AnyAsync(c => c.CourseCode == course.CourseCode))
 {
 ModelState.AddModelError("CourseCode", "Course code already exists");
          return View(course);
     }

       _context.Courses.Add(course);
     await _context.SaveChangesAsync();

    TempData["SuccessMessage"] = $"Course {course.CourseName} has been added successfully! You can assign the course to classes in 'Course Class Management'.";
   return RedirectToAction(nameof(Index));
      }

    return View(course);
  }

// GET: Course/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
       if (id == null) return NotFound();

         var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();

            return View(course);
   }

        // POST: Course/Edit/5
    [HttpPost]
 [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course course)
        {
  if (id != course.CourseId) return NotFound();

      if (ModelState.IsValid)
       {
   try
     {
      if (await _context.Courses.AnyAsync(c => c.CourseCode == course.CourseCode && c.CourseId != id))
     {
  ModelState.AddModelError("CourseCode", "Course code already exists");
       return View(course);
      }

 _context.Update(course);
   await _context.SaveChangesAsync();

    TempData["SuccessMessage"] = $"Course {course.CourseName} has been updated successfully!";
       return RedirectToAction(nameof(Index));
   }
         catch (DbUpdateConcurrencyException)
    {
          if (!await CourseExists(course.CourseId))
      return NotFound();
          throw;
    }
  }

    return View(course);
   }

     // POST: Course/Delete/5
  [HttpPost]
  [ValidateAntiForgeryToken]
      public async Task<IActionResult> Delete(int id)
   {
  var course = await _context.Courses
    .Include(c => c.CourseClasses)
   .ThenInclude(cc => cc.Grades)
  .Include(c => c.CourseClasses)
        .ThenInclude(cc => cc.Attendances)
  .FirstOrDefaultAsync(c => c.CourseId == id);

   if (course == null)
 return Json(new { success = false, message = "Course not found" });

    // Kiểm tra có lớp môn học đang hoạt động không
      var activeCourseClasses = course.CourseClasses?.Where(cc => cc.IsActive).ToList();
      if (activeCourseClasses != null && activeCourseClasses.Any())
      {
     return Json(new
    {
  success = false,
 message = $"Cannot delete course {course.CourseName} because there are {activeCourseClasses.Count} active course classes. Please deactivate these classes first."
    });
   }

       try
       {
       // Xóa tất cả Attendances liên quan
  if (course.CourseClasses != null)
    {
     foreach (var courseClass in course.CourseClasses)
         {
           if (courseClass.Attendances != null && courseClass.Attendances.Any())
  {
      _context.Attendances.RemoveRange(courseClass.Attendances);
              }

    // Xóa tất cả Grades liên quan
  if (courseClass.Grades != null && courseClass.Grades.Any())
      {
       _context.Grades.RemoveRange(courseClass.Grades);
         }
  }

        // Xóa tất cả CourseClasses
    _context.CourseClasses.RemoveRange(course.CourseClasses);
    }

          // Xóa Course
         _context.Courses.Remove(course);
   await _context.SaveChangesAsync();

  return Json(new
{
   success = true,
   message = $"Course {course.CourseName} and all related data have been deleted successfully!"
    });
   }
            catch (Exception ex)
      {
     _logger.LogError(ex, "Error deleting course");
     return Json(new
      {
   success = false,
     message = $"An error occurred while deleting the course: {ex.Message}"
      });
    }
  }

  private async Task<bool> CourseExists(int id)
{
        return await _context.Courses.AnyAsync(c => c.CourseId == id);
  }

    }
}
