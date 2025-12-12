using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CourseClassController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CourseClassController> _logger;

   public CourseClassController(ApplicationDbContext context, ILogger<CourseClassController> logger)
    {
            _context = context;
            _logger = logger;
        }

   // GET: CourseClass/Index
     public async Task<IActionResult> Index(int? semesterId)
        {
            var courseClassesQuery = _context.CourseClasses
     .Include(cc => cc.Course)
     .Include(cc => cc.Class)
              .Include(cc => cc.Semester)
      .Include(cc => cc.Teacher)
                .ThenInclude(t => t!.User)
    .AsQueryable();

   // Lọc theo học kỳ nếu có
     if (semesterId.HasValue)
       {
      courseClassesQuery = courseClassesQuery.Where(cc => cc.SemesterId == semesterId.Value);
            }

            var courseClasses = await courseClassesQuery
            .OrderByDescending(cc => cc.Semester!.StartDate)
  .ThenBy(cc => cc.Course!.CourseName)
  .ToListAsync();

        // Lấy danh sách học kỳ cho filter
          ViewBag.Semesters = await _context.Semesters
    .OrderByDescending(s => s.StartDate)
     .ToListAsync();
            ViewBag.SelectedSemesterId = semesterId;

      return View(courseClasses);
        }

        // GET: CourseClass/Create
      public async Task<IActionResult> Create()
    {
            await LoadViewBagData();
   return View();
    }
        
        // POST: CourseClass/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CourseClass courseClass)
        {
            // Kiểm tra lớp có tồn tại không
            var selectedClass = await _context.Classes
                .Include(c => c.ClassTeacher)
                    .ThenInclude(t => t!.User)
                .FirstOrDefaultAsync(c => c.ClassId == courseClass.ClassId);
            if (selectedClass == null)
            {
                ModelState.AddModelError("ClassId", "Lớp không tồn tại.");
            }

            // Tự động lấy giáo viên từ lớp
            if (selectedClass != null && selectedClass.TeacherId.HasValue)
            {
                var teacherId = selectedClass.TeacherId.Value;
                
                // Verify teacher exists and has valid User
                var teacher = await _context.Teachers
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.TeacherId == teacherId);
                
                if (teacher == null || teacher.User == null || string.IsNullOrEmpty(teacher.UserId))
                {
                    ModelState.AddModelError("ClassId", 
                        $"Lớp này có giáo viên chủ nhiệm không hợp lệ. Vui lòng cập nhật giáo viên chủ nhiệm cho lớp trước khi tạo lớp môn học.");
                }
                else
                {
                    // Giáo viên hợp lệ, tự động gán
                    courseClass.TeacherId = teacherId;
                }
            }
            else
            {
                ModelState.AddModelError("ClassId", 
                    "Lớp này chưa có giáo viên chủ nhiệm. Vui lòng gán giáo viên chủ nhiệm cho lớp trước khi tạo lớp môn học.");
            }

            // Kiểm tra học kỳ có tồn tại không
            var semester = await _context.Semesters.FirstOrDefaultAsync(s => s.SemesterId == courseClass.SemesterId);
            if (semester == null)
            {
                ModelState.AddModelError("SemesterId", "Học kỳ không tồn tại.");
            }

            // Validate StartDate và EndDate
            if (courseClass.StartDate.HasValue && courseClass.EndDate.HasValue)
            {
                if (courseClass.StartDate.Value > courseClass.EndDate.Value)
                {
                    ModelState.AddModelError("EndDate", "Ngày kết thúc phải sau ngày bắt đầu.");
                }
                
                // Kiểm tra ngày có nằm trong phạm vi học kỳ không (nếu có học kỳ)
                if (semester != null)
                {
                    if (courseClass.StartDate.Value < semester.StartDate || courseClass.StartDate.Value > semester.EndDate)
                    {
                        ModelState.AddModelError("StartDate", $"Ngày bắt đầu phải nằm trong phạm vi học kỳ ({semester.StartDate:dd/MM/yyyy} - {semester.EndDate:dd/MM/yyyy}).");
                    }
                    if (courseClass.EndDate.Value < semester.StartDate || courseClass.EndDate.Value > semester.EndDate)
                    {
                        ModelState.AddModelError("EndDate", $"Ngày kết thúc phải nằm trong phạm vi học kỳ ({semester.StartDate:dd/MM/yyyy} - {semester.EndDate:dd/MM/yyyy}).");
                    }
                }
            }
            else
            {
                if (!courseClass.StartDate.HasValue)
                {
                    ModelState.AddModelError("StartDate", "Vui lòng chọn ngày bắt đầu.");
                }
                if (!courseClass.EndDate.HasValue)
                {
                    ModelState.AddModelError("EndDate", "Vui lòng chọn ngày kết thúc.");
                }
            }

            if (ModelState.IsValid)
            {
                // Kiểm tra trùng lặp: cùng môn học, lớp, học kỳ
                if (await _context.CourseClasses.AnyAsync(cc =>
                    cc.CourseId == courseClass.CourseId &&
                    cc.ClassId == courseClass.ClassId &&
                    cc.SemesterId == courseClass.SemesterId))
                {
                    ModelState.AddModelError("", "Lớp môn học này đã tồn tại!");
                    await LoadViewBagData();
                    return View(courseClass);
                }

                _context.CourseClasses.Add(courseClass);
                await _context.SaveChangesAsync();

                // Tự động tạo bản ghi điểm cho tất cả sinh viên trong lớp
                await CreateGradesForClass(courseClass.CourseClassId, courseClass.ClassId);

                TempData["SuccessMessage"] = "Đã thêm lớp môn học thành công!";
                return RedirectToAction(nameof(Index));
            }

            await LoadViewBagData();
            return View(courseClass);
        }

        // GET: CourseClass/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Teacher)
                    .ThenInclude(t => t!.User)
                .FirstOrDefaultAsync(cc => cc.CourseClassId == id);
            if (courseClass == null) return NotFound();

            await LoadViewBagData();
            return View(courseClass);
        }

        // POST: CourseClass/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CourseClass courseClass)
        {
            if (id != courseClass.CourseClassId) return NotFound();

            // Kiểm tra lớp có tồn tại không
            var selectedClass = await _context.Classes
                .Include(c => c.ClassTeacher)
                    .ThenInclude(t => t!.User)
                .FirstOrDefaultAsync(c => c.ClassId == courseClass.ClassId);
            if (selectedClass == null)
            {
                ModelState.AddModelError("ClassId", "Lớp không tồn tại.");
            }

            // Tự động lấy giáo viên từ lớp
            if (selectedClass != null && selectedClass.TeacherId.HasValue)
            {
                var teacherId = selectedClass.TeacherId.Value;
                
                // Verify teacher exists and has valid User
                var teacher = await _context.Teachers
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.TeacherId == teacherId);
                
                if (teacher == null || teacher.User == null || string.IsNullOrEmpty(teacher.UserId))
                {
                    ModelState.AddModelError("ClassId", 
                        $"Lớp này có giáo viên chủ nhiệm không hợp lệ. Vui lòng cập nhật giáo viên chủ nhiệm cho lớp trước khi chỉnh sửa lớp môn học.");
                }
                else
                {
                    // Giáo viên hợp lệ, tự động gán
                    courseClass.TeacherId = teacherId;
                }
            }
            else
            {
                ModelState.AddModelError("ClassId", 
                    "Lớp này chưa có giáo viên chủ nhiệm. Vui lòng gán giáo viên chủ nhiệm cho lớp trước khi chỉnh sửa lớp môn học.");
            }

            // Kiểm tra học kỳ có tồn tại không
            var semester = await _context.Semesters.FirstOrDefaultAsync(s => s.SemesterId == courseClass.SemesterId);
            if (semester == null)
            {
                ModelState.AddModelError("SemesterId", "Học kỳ không tồn tại.");
            }

            // Validate StartDate và EndDate
            if (courseClass.StartDate.HasValue && courseClass.EndDate.HasValue)
            {
                if (courseClass.StartDate.Value > courseClass.EndDate.Value)
                {
                    ModelState.AddModelError("EndDate", "Ngày kết thúc phải sau ngày bắt đầu.");
                }
                
                // Kiểm tra ngày có nằm trong phạm vi học kỳ không (nếu có học kỳ)
                if (semester != null)
                {
                    if (courseClass.StartDate.Value < semester.StartDate || courseClass.StartDate.Value > semester.EndDate)
                    {
                        ModelState.AddModelError("StartDate", $"Ngày bắt đầu phải nằm trong phạm vi học kỳ ({semester.StartDate:dd/MM/yyyy} - {semester.EndDate:dd/MM/yyyy}).");
                    }
                    if (courseClass.EndDate.Value < semester.StartDate || courseClass.EndDate.Value > semester.EndDate)
                    {
                        ModelState.AddModelError("EndDate", $"Ngày kết thúc phải nằm trong phạm vi học kỳ ({semester.StartDate:dd/MM/yyyy} - {semester.EndDate:dd/MM/yyyy}).");
                    }
                }
            }
            else
            {
                if (!courseClass.StartDate.HasValue)
                {
                    ModelState.AddModelError("StartDate", "Vui lòng chọn ngày bắt đầu.");
                }
                if (!courseClass.EndDate.HasValue)
                {
                    ModelState.AddModelError("EndDate", "Vui lòng chọn ngày kết thúc.");
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Kiểm tra trùng lặp
                    if (await _context.CourseClasses.AnyAsync(cc =>
                        cc.CourseId == courseClass.CourseId &&
                        cc.ClassId == courseClass.ClassId &&
                        cc.SemesterId == courseClass.SemesterId &&
                        cc.CourseClassId != id))
                    {
                        ModelState.AddModelError("", "Lớp môn học này đã tồn tại!");
                        await LoadViewBagData();
                        return View(courseClass);
                    }

                    _context.Update(courseClass);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Đã cập nhật lớp môn học thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await CourseClassExists(courseClass.CourseClassId))
                        return NotFound();
                    throw;
                }
            }

            await LoadViewBagData();
            return View(courseClass);
        }

        // GET: CourseClass/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Class)
                .Include(cc => cc.Semester)
                .Include(cc => cc.Teacher)
                    .ThenInclude(t => t!.User)
                .Include(cc => cc.Grades)
                    .ThenInclude(g => g.Student)
                        .ThenInclude(s => s!.User)
                .Include(cc => cc.CourseRegistrations)
                    .ThenInclude(cr => cr.Student)
                        .ThenInclude(s => s!.User)
                .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

            if (courseClass == null) return NotFound();

            return View(courseClass);
        }

        // POST: CourseClass/Delete/5
        [HttpPost]
[ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
   {
            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Grades)
                .Include(cc => cc.Attendances)
                .Include(cc => cc.CourseMaterials)
                .Include(cc => cc.OnlineTests)
                .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

            if (courseClass == null)
    return Json(new { success = false, message = "Không tìm thấy lớp môn học" });

            // Kiểm tra có dữ liệu liên quan không
     if (courseClass.Grades.Any(g => g.AverageScore.HasValue) || courseClass.Attendances.Any())
         {
        return Json(new { 
       success = false, 
   message = "Không thể xóa lớp môn học đã có dữ liệu điểm hoặc điểm danh!" 
       });
            }

            try
{
                // Xóa các bản ghi điểm rỗng
                _context.Grades.RemoveRange(courseClass.Grades);

                // Xóa các đăng ký môn học liên quan (nếu có)
                var registrations = await _context.CourseRegistrations
                    .Where(cr => cr.CourseClassId == id)
                    .ToListAsync();
                if (registrations.Any())
                {
                    _context.CourseRegistrations.RemoveRange(registrations);
                }

                _context.CourseClasses.Remove(courseClass);
                await _context.SaveChangesAsync();

      return Json(new { success = true, message = "Đã xóa lớp môn học thành công!" });
            }
            catch (Exception ex)
   {
        _logger.LogError(ex, "Error deleting course class");
         return Json(new { success = false, message = "Có lỗi xảy ra khi xóa lớp môn học" });
       }
        }

      private async Task LoadViewBagData()
        {
       ViewBag.Courses = await _context.Courses
            .OrderBy(c => c.CourseName)
         .ToListAsync();

  ViewBag.Classes = await _context.Classes
      .OrderBy(c => c.ClassName)
      .ToListAsync();

   ViewBag.Semesters = await _context.Semesters
    .Where(s => s.IsActive)
 .OrderByDescending(s => s.StartDate)
    .ToListAsync();

        }

        private async Task CreateGradesForClass(int courseClassId, int classId)
        {
var students = await _context.Students
    .Where(s => s.ClassId == classId)
     .ToListAsync();

    foreach (var student in students)
   {
    // Kiểm tra xem đã có bản ghi điểm chưa
  if (!await _context.Grades.AnyAsync(g => g.CourseClassId == courseClassId && g.StudentId == student.StudentId))
     {
        var grade = new Grade
      {
          CourseClassId = courseClassId,
              StudentId = student.StudentId
       };
  _context.Grades.Add(grade);
       }
   }

  await _context.SaveChangesAsync();
      }

        private async Task<bool> CourseClassExists(int id)
        {
    return await _context.CourseClasses.AnyAsync(cc => cc.CourseClassId == id);
  }
    }
}
