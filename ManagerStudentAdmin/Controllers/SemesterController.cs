using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SemesterController : Controller
    {
  private readonly ApplicationDbContext _context;
 private readonly ILogger<SemesterController> _logger;

   public SemesterController(ApplicationDbContext context, ILogger<SemesterController> logger)
 {
            _context = context;
   _logger = logger;
   }

        // GET: Semester
        public async Task<IActionResult> Index()
        {
var semesters = await _context.Semesters
.OrderByDescending(s => s.StartDate)
       .ToListAsync();

  return View(semesters);
     }

  // GET: Semester/Create
     public IActionResult Create()
   {
return View();
   }

 // POST: Semester/Create
        [HttpPost]
 [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Semester semester)
   {
     if (ModelState.IsValid)
   {
if (await _context.Semesters.AnyAsync(s => s.SemesterCode == semester.SemesterCode))
  {
   ModelState.AddModelError("SemesterCode", "Mã học kỳ đã tồn tại");
      return View(semester);
       }

      _context.Semesters.Add(semester);
       await _context.SaveChangesAsync();

  TempData["SuccessMessage"] = $"Đã thêm học kỳ {semester.SemesterName} thành công!";
     return RedirectToAction(nameof(Index));
  }

  return View(semester);
        }

        // GET: Semester/Edit/5
 public async Task<IActionResult> Edit(int? id)
   {
       if (id == null) return NotFound();

  var semester = await _context.Semesters.FindAsync(id);
   if (semester == null) return NotFound();

     return View(semester);
        }

 // POST: Semester/Edit/5
      [HttpPost]
 [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Semester semester)
        {
       if (id != semester.SemesterId) return NotFound();

if (ModelState.IsValid)
            {
       try
    {
       if (await _context.Semesters.AnyAsync(s => s.SemesterCode == semester.SemesterCode && s.SemesterId != id))
 {
       ModelState.AddModelError("SemesterCode", "Mã học kỳ đã tồn tại");
  return View(semester);
    }

  _context.Update(semester);
   await _context.SaveChangesAsync();

       TempData["SuccessMessage"] = $"Đã cập nhật học kỳ {semester.SemesterName} thành công!";
  return RedirectToAction(nameof(Index));
  }
       catch (DbUpdateConcurrencyException)
  {
      if (!await SemesterExists(semester.SemesterId))
         return NotFound();
    throw;
       }
   }

   return View(semester);
  }

     // POST: Semester/Delete/5
[HttpPost]
        [ValidateAntiForgeryToken]
  public async Task<IActionResult> Delete(int id)
        {
   var semester = await _context.Semesters
 .Include(s => s.CourseClasses)
       .FirstOrDefaultAsync(s => s.SemesterId == id);

   if (semester == null)
    return Json(new { success = false, message = "Không tìm thấy học kỳ" });

 if (semester.CourseClasses != null && semester.CourseClasses.Any())
{
     return Json(new
     {
 success = false,
 message = $"Không thể xóa học kỳ {semester.SemesterName} vì đang có lớp môn học"
      });
    }

  try
            {
       _context.Semesters.Remove(semester);
  await _context.SaveChangesAsync();

   return Json(new
{
 success = true,
   message = $"Đã xóa học kỳ {semester.SemesterName} thành công!"
        });
      }
   catch (Exception ex)
    {
    _logger.LogError(ex, "Error deleting semester");
 return Json(new
 {
       success = false,
message = "Có lỗi xảy ra khi xóa học kỳ"
   });
   }
        }

private async Task<bool> SemesterExists(int id)
{
        return await _context.Semesters.AnyAsync(s => s.SemesterId == id);
   }
    }
}
