using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.Services;
using ManagerStudentAdmin.ViewModels;

namespace ManagerStudentAdmin.Controllers
{
    /// <summary>
    /// Controller for Teachers - View classes, manage grades
    /// </summary>
    [Authorize(Roles = "Teacher")]
  public class TeacherController : Controller
    {
private readonly ApplicationDbContext _context;
 private readonly UserManager<ApplicationUser> _userManager;
     private readonly ILogger<TeacherController> _logger;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly INotificationService _notificationService;

        public TeacherController(
   ApplicationDbContext context,
   UserManager<ApplicationUser> userManager,
    ILogger<TeacherController> logger,
    IWebHostEnvironment webHostEnvironment,
    INotificationService notificationService)
        {
        _context = context;
        _userManager = userManager;
            _logger = logger;
     _webHostEnvironment = webHostEnvironment;
            _notificationService = notificationService;
      }

        // GET: Teacher/Index - Dashboard
        public async Task<IActionResult> Index()
  {
      var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
        .Include(t => t.User)
           .FirstOrDefaultAsync(t => t.UserId == user!.Id);

if (teacher == null)
            {
                return NotFound("Teacher information not found.");
       }

      // Get course classes the teacher is teaching
         var courseClasses = await _context.CourseClasses
          .Include(cc => cc.Course)
                .Include(cc => cc.Class)
     .Include(cc => cc.Semester)
       .Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
             .ToListAsync();

            // Calculate total students being taught (from approved CourseRegistrations)
            // Support both English and Vietnamese status values for backward compatibility
            var courseClassIds = courseClasses.Select(cc => cc.CourseClassId).ToList();
            var totalStudents = await _context.CourseRegistrations
                .Where(cr => courseClassIds.Contains(cr.CourseClassId) && 
                             (cr.Status == "Approved" || cr.Status == "Đã duyệt"))
                .Select(cr => cr.StudentId)
                .Distinct()
                .CountAsync();

            // Calculate total tests
            var totalTests = await _context.OnlineTests
                .Where(t => courseClassIds.Contains(t.CourseClassId))
                .CountAsync();

      ViewBag.Teacher = teacher;
  ViewBag.CourseClasses = courseClasses;
            ViewBag.TotalStudents = totalStudents;
            ViewBag.TotalTests = totalTests;

            return View();
        }

        // GET: Teacher/MyCourses - Courses being taught
        public async Task<IActionResult> MyCourses()
        {
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
  .FirstOrDefaultAsync(t => t.UserId == user!.Id);

         if (teacher == null)
            {
    return NotFound();
   }

         var courseClasses = await _context.CourseClasses
      .Include(cc => cc.Course)
        .Include(cc => cc.Class)
           .Include(cc => cc.Semester)
     .Where(cc => cc.TeacherId == teacher.TeacherId)
  .OrderByDescending(cc => cc.Semester!.StartDate)
      .ToListAsync();

      return View(courseClasses);
        }

        // GET: Teacher/MyClasses - Classes being taught (as homeroom teacher)
        public async Task<IActionResult> MyClasses()
        {
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null)
            {
                return NotFound();
            }

            var classes = await _context.Classes
                .Include(c => c.Students)
                    .ThenInclude(s => s.User)
                .Where(c => c.TeacherId == teacher.TeacherId)
                .OrderBy(c => c.ClassName)
                .ToListAsync();

            // Calculate number of students for each class (including students who registered for classes)
            foreach (var classItem in classes)
            {
                // Get list of StudentId from Class
                var classStudentIds = classItem.Students?.Select(s => s.StudentId).ToList() ?? new List<int>();

                // Get list of StudentId from CourseRegistrations (approved)
                var registeredStudentIds = await _context.CourseRegistrations
                    .Include(cr => cr.CourseClass)
                    .Where(cr => cr.CourseClass!.ClassId == classItem.ClassId 
                        && (cr.Status == "Đã duyệt" || cr.Status == "Approved"))
                    .Select(cr => cr.StudentId)
                    .Distinct()
                    .ToListAsync();

                // Combine and remove duplicates
                var allStudentIds = classStudentIds.Union(registeredStudentIds).Distinct().ToList();

                // Total unique students
                ViewData[$"StudentCount_{classItem.ClassId}"] = allStudentIds.Count;
            }

            return View(classes);
        }

        // GET: Teacher/ClassDetails/5 - Class details
        public async Task<IActionResult> ClassDetails(int? id)
        {
            if (id == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null) return NotFound();

            var classItem = await _context.Classes
                .Include(c => c.Students)
                    .ThenInclude(s => s.User)
                .Include(c => c.ClassTeacher)
                    .ThenInclude(t => t!.User)
                .FirstOrDefaultAsync(c => c.ClassId == id);

            if (classItem == null) return NotFound();

            // Check permission: only teacher who is homeroom teacher can view
            if (classItem.TeacherId != teacher.TeacherId)
            {
                return Forbid();
            }

            var studentLookup = new Dictionary<int, ClassStudentViewModel>();

            var directStudents = classItem.Students?.ToList() ?? new List<Student>();
            foreach (var student in directStudents)
            {
                studentLookup[student.StudentId] = new ClassStudentViewModel
                {
                    Student = student,
                    Status = student.Status ?? "Not updated"
                };
            }

            var registeredStudents = await _context.CourseRegistrations
                .Include(cr => cr.CourseClass)
                .Include(cr => cr.Student)!
                    .ThenInclude(s => s.User)
                .Where(cr => (cr.Status == "Đã duyệt" || cr.Status == "Approved")
                    && cr.CourseClass != null
                    && cr.CourseClass.ClassId == classItem.ClassId
                    && cr.Student != null)
                .Select(cr => new
                {
                    cr.Student,
                    cr.Status
                })
                .ToListAsync();

            foreach (var entry in registeredStudents)
            {
                if (entry.Student == null)
                {
                    continue;
                }

                studentLookup[entry.Student.StudentId] = new ClassStudentViewModel
                {
                    Student = entry.Student,
                    Status = entry.Status ?? "Not updated"
                };
            }

            var allStudents = studentLookup.Values
                .OrderBy(s => s.Student.StudentCode)
                .ToList();

            ViewBag.StudentList = allStudents;

            return View(classItem);
        }

        // GET: Teacher/StudentList/5 - List of students in course class
        public async Task<IActionResult> StudentList(int? id)
        {
            if (id == null)
            {
       return NotFound();
            }

         var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
   .Include(cc => cc.Class)
      .Include(cc => cc.Semester)
         .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

    if (courseClass == null)
     {
       return NotFound();
     }

            // Check access permission
 var user = await _userManager.GetUserAsync(User);
      var teacher = await _context.Teachers
       .FirstOrDefaultAsync(t => t.UserId == user!.Id);

      if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
 {
          return Forbid();
            }

            // Get students who have registered and been approved for this course class
            var registeredStudents = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                    .ThenInclude(s => s!.User)
                .Where(cr => cr.CourseClassId == id 
                    && (cr.Status == "Đã duyệt" || cr.Status == "Approved")
                    && cr.Student != null)
                .Select(cr => cr.Student!)
                .OrderBy(s => s.StudentCode)
                .ToListAsync();

            // Set registered students to the Class.Students collection for view compatibility
            if (courseClass.Class != null)
            {
                courseClass.Class.Students = registeredStudents;
            }

            return View(courseClass);
     }

        // GET: Teacher/ManageGrades/5 - Manage grades
        public async Task<IActionResult> ManageGrades(int? id)
  {
      if (id == null)
         {
    return NotFound();
 }

         var courseClass = await _context.CourseClasses
          .Include(cc => cc.Course)
      .Include(cc => cc.Class)
        .ThenInclude(c => c!.Students)
                 .ThenInclude(s => s.User)
                .Include(cc => cc.Semester)
     .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

    if (courseClass == null)
      {
         return NotFound();
          }

            // Check permission
      var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
     .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
            {
     return Forbid();
        }

     // Get grades of students
     var grades = await _context.Grades
    .Include(g => g.Student)
     .ThenInclude(s => s!.User)
         .Where(g => g.CourseClassId == id)
        .OrderBy(g => g.Student!.StudentCode)
 .ToListAsync();

            // Calculate Attendance score automatically from Attendance table for each student
            foreach (var grade in grades)
            {
                // Get all attendance records of student in this course class
                var attendances = await _context.Attendances
                    .Where(a => a.StudentId == grade.StudentId && a.CourseClassId == id)
                    .ToListAsync();

                if (attendances.Any())
                {
                    // Calculate score: (Number of present / Total sessions) * 10
                    // Present = 1, Excused absence = 0.5, Unexcused absence = 0, Late = 0.75
                    decimal totalScore = 0;
                    int totalSessions = attendances.Count;

                    foreach (var att in attendances)
                    {
                        switch (att.Status?.ToLower())
                        {
                            case "present":
                                totalScore += 1;
                                break;
                            case "excused absence":
                                totalScore += 0.5m;
                                break;
                            case "unexcused absence":
                                totalScore += 0;
                                break;
                            case "late":
                                totalScore += 0.75m;
                                break;
                            default:
                                totalScore += 1; // Default is present
                                break;
                        }
                    }

                    // Calculate attendance score (0-10)
                    decimal attendanceScore = totalSessions > 0 
                        ? (totalScore / totalSessions) * 10m 
                        : 0;

                    // Update Attendance score if not set or needs update
                    if (!grade.AttendanceScore.HasValue || grade.AttendanceScore != attendanceScore)
                    {
                        grade.AttendanceScore = Math.Round(attendanceScore, 2);
                    }
                }
            }

            await _context.SaveChangesAsync();

  ViewBag.CourseClass = courseClass;
    return View(grades);
      }

     // POST: Teacher/UpdateGrade
 [HttpPost]
   [ValidateAntiForgeryToken]
      public async Task<IActionResult> UpdateGrade(int gradeId, decimal? attendanceScore, 
    decimal? midtermScore, decimal? finalScore)
        {
            var grade = await _context.Grades.FindAsync(gradeId);
   if (grade == null)
            {
     return Json(new { success = false, message = "Grade not found" });
      }

            // Check permission
     var courseClass = await _context.CourseClasses
          .FirstOrDefaultAsync(cc => cc.CourseClassId == grade.CourseClassId);

       var user = await _userManager.GetUserAsync(User);
      var teacher = await _context.Teachers
    .FirstOrDefaultAsync(t => t.UserId == user!.Id);

          if (teacher == null || courseClass?.TeacherId != teacher.TeacherId)
            {
     return Json(new { success = false, message = "Không có quyền" });
      }

  // Update grade - Attendance is calculated automatically from Attendance table
            // Recalculate Attendance score from Attendance table
            var attendances = await _context.Attendances
                .Where(a => a.StudentId == grade.StudentId && a.CourseClassId == grade.CourseClassId)
                .ToListAsync();

            if (attendances.Any())
            {
                decimal totalScore = 0;
                int totalSessions = attendances.Count;

                foreach (var att in attendances)
                {
                    switch (att.Status?.ToLower())
                    {
                        case "present":
                            totalScore += 1;
                            break;
                        case "excused absence":
                            totalScore += 0.5m;
                            break;
                        case "unexcused absence":
                            totalScore += 0;
                            break;
                        case "late":
                            totalScore += 0.75m;
                            break;
                        default:
                            totalScore += 1;
                            break;
                    }
                }

                grade.AttendanceScore = totalSessions > 0 
                    ? Math.Round((totalScore / totalSessions) * 10m, 2) 
                    : 0;
            }

            grade.MidtermScore = midtermScore;
            grade.FinalScore = finalScore;

          // Calculate average score (10% attendance + 30% midterm + 60% final)
            if (grade.AttendanceScore.HasValue && midtermScore.HasValue && finalScore.HasValue)
        {
grade.AverageScore = (grade.AttendanceScore.Value * 0.1m) + 
       (midtermScore.Value * 0.3m) + 
     (finalScore.Value * 0.6m);

      // Letter grade
     grade.LetterGrade = grade.AverageScore switch
    {
        >= 8.5m => "A",
    >= 8.0m => "B+",
             >= 7.0m => "B",
            >= 6.5m => "C+",
          >= 5.5m => "C",
      >= 5.0m => "D",
          _ => "F"
        };
        }

            grade.UpdatedDate = DateTime.Now;
            await _context.SaveChangesAsync();

            // Update student's GPA
            if (grade.AverageScore.HasValue)
            {
                var student = await _context.Students
                    .Include(s => s.Grades)
                        .ThenInclude(g => g.CourseClass)
                            .ThenInclude(cc => cc!.Course)
                    .FirstOrDefaultAsync(s => s.StudentId == grade.StudentId);

                if (student != null)
                {
                    // Calculate GPA: Sum (Average Score * Credits) / Total Credits
                    decimal totalCredits = 0;
                    decimal totalGradePoints = 0;

                    foreach (var g in student.Grades)
                    {
                        if (g.AverageScore.HasValue && g.CourseClass?.Course != null)
                        {
                            totalCredits += g.CourseClass.Course.Credits;
                            totalGradePoints += g.AverageScore.Value * g.CourseClass.Course.Credits;
                        }
                    }

                    if (totalCredits > 0)
                    {
                        student.GPA = Math.Round(totalGradePoints / totalCredits, 2);
                    }
                }
            }

            await _context.SaveChangesAsync();

 return Json(new { success = true, message = "Grade updated successfully" });
        }


        #region Course Material Management

   // GET: Teacher/MaterialsList - List all materials
        public async Task<IActionResult> MaterialsList()
        {
 var user = await _userManager.GetUserAsync(User);
 var teacher = await _context.Teachers
   .FirstOrDefaultAsync(t => t.UserId == user!.Id);

  if (teacher == null)
          {
    return NotFound();
 }

            // Get all course classes of teacher
    var courseClassIds = await _context.CourseClasses
    .Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
       .Select(cc => cc.CourseClassId)
 .ToListAsync();

            // Get all materials
  var materials = await _context.CourseMaterials
    .Include(m => m.CourseClass)
             .ThenInclude(cc => cc!.Course)
 .Include(m => m.CourseClass)
    .ThenInclude(cc => cc!.Class)
    .Include(m => m.Uploader)
      .Where(m => courseClassIds.Contains(m.CourseClassId))
      .OrderByDescending(m => m.UploadDate)
      .ToListAsync();

            return View(materials);
        }

   // GET: Teacher/CourseMaterials/5 - List materials of course class
        public async Task<IActionResult> CourseMaterials(int? id)
        {
            if (id == null)
            {
    return NotFound();
            }

            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
             .Include(cc => cc.Class)
        .Include(cc => cc.Semester)
           .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

   if (courseClass == null)
   {
        return NotFound();
            }

     // Check permission
    var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
        .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
            {
     return Forbid();
}

            var materials = await _context.CourseMaterials
                .Include(m => m.Uploader)
     .Where(m => m.CourseClassId == id)
                .OrderByDescending(m => m.UploadDate)
    .ToListAsync();

       ViewBag.CourseClass = courseClass;
   return View(materials);
        }

        // GET: Teacher/UploadMaterial/5
        public async Task<IActionResult> UploadMaterial(int? id)
  {
          if (id == null)
     {
return NotFound();
      }

            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
   .Include(cc => cc.Class)
                .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

            if (courseClass == null)
    {
    return NotFound();
  }

            // Check permission
 var user = await _userManager.GetUserAsync(User);
 var teacher = await _context.Teachers
        .FirstOrDefaultAsync(t => t.UserId == user!.Id);

if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
            {
           return Forbid();
      }

            ViewBag.CourseClass = courseClass;
            return View(new CourseMaterial { CourseClassId = id.Value });
    }

        // POST: Teacher/UploadMaterial
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadMaterial(int courseClassId, string materialName, 
 string? description, IFormFile file)
    {
            // Check permission trước
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
      .FirstOrDefaultAsync(t => t.UserId == user!.Id);
    
    var courseClass = await _context.CourseClasses
        .Include(cc => cc.Course)
        .Include(cc => cc.Class)
     .FirstOrDefaultAsync(cc => cc.CourseClassId == courseClassId);

    if (courseClass == null)
    {
        return NotFound();
    }

 if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
    {
        return Forbid();
    }

    // Check file
    if (file == null || file.Length == 0)
    {
        TempData["ErrorMessage"] = "Please select a file to upload!";
        ViewBag.CourseClass = courseClass;
     return View(new CourseMaterial { CourseClassId = courseClassId });
    }

    // Check file size (max 50MB)
    if (file.Length > 50 * 1024 * 1024)
    {
        TempData["ErrorMessage"] = "File exceeds 50MB!";
 ViewBag.CourseClass = courseClass;
        return View(new CourseMaterial { CourseClassId = courseClassId });
    }

    // Check material name
    if (string.IsNullOrWhiteSpace(materialName))
    {
        TempData["ErrorMessage"] = "Please enter material name!";
        ViewBag.CourseClass = courseClass;
     return View(new CourseMaterial { CourseClassId = courseClassId });
    }

    try
    {
      // Save file
        var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "materials");
        Directory.CreateDirectory(uploadsFolder);

    var uniqueFileName = $"{Guid.NewGuid()}_{file.FileName}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
    await file.CopyToAsync(fileStream);
    }

        // Create record in database
 var material = new CourseMaterial
        {
 CourseClassId = courseClassId,
        MaterialName = materialName,
            Description = description,
 FilePath = $"/uploads/materials/{uniqueFileName}",
  FileType = Path.GetExtension(file.FileName),
    FileSize = file.Length,
      UploadedBy = user!.Id,
      UploadDate = DateTime.Now
        };

        _context.CourseMaterials.Add(material);
        await _context.SaveChangesAsync();

  TempData["SuccessMessage"] = "Material uploaded successfully!";
        return RedirectToAction(nameof(CourseMaterials), new { id = courseClassId });
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error uploading material");
        TempData["ErrorMessage"] = "An error occurred while uploading the material!";
        ViewBag.CourseClass = courseClass;
        return View(new CourseMaterial { CourseClassId = courseClassId });
    }
}
        // POST: Teacher/DeleteMaterial
    [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteMaterial(int id)
      {
      var material = await _context.CourseMaterials.FindAsync(id);
        
            if (material == null)
          {
        return Json(new { success = false, message = "Material not found" });
 }

    // Check permissions
            var user = await _userManager.GetUserAsync(User);
            if (material.UploadedBy != user!.Id)
   {
                return Json(new { success = false, message = "You don't have permission to delete this material" });
            }

          try
   {
     // Delete physical file
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, material.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
           {
       System.IO.File.Delete(filePath);
                }

      _context.CourseMaterials.Remove(material);
            await _context.SaveChangesAsync();

      return Json(new { success = true, message = "Material deleted successfully!" });
   }
         catch (Exception ex)
      {
       _logger.LogError(ex, "Error deleting material");
        return Json(new { success = false, message = "An error occurred while deleting the material" });
            }
        }

        // GET: Teacher/SelectClassForMaterial - Select class to upload material
        public async Task<IActionResult> SelectClassForMaterial()
        {
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null)
            {
                return NotFound();
            }

            var courseClasses = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Class)
                .Include(cc => cc.Semester)
                .Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
                .OrderByDescending(cc => cc.Semester!.StartDate)
                .ToListAsync();

            ViewBag.ActionName = "UploadMaterial";
            ViewBag.Title = "Select Class to Upload Material";
            return View("SelectClass", courseClasses);
        }

        // GET: Teacher/SelectClassForAttendance - Select class for attendance
        public async Task<IActionResult> SelectClassForAttendance()
        {
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null)
            {
                return NotFound();
            }

            var courseClasses = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Class)
                .Include(cc => cc.Semester)
                .Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
                .OrderByDescending(cc => cc.Semester!.StartDate)
                .ToListAsync();

            ViewBag.ActionName = "Attendance";
            ViewBag.Title = "Select Class for Attendance";
            return View("SelectClass", courseClasses);
        }

        // GET: Teacher/SelectClassForGrade - Select class to manage grades
        public async Task<IActionResult> SelectClassForGrade()
        {
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null)
            {
                return NotFound();
            }

            var courseClasses = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Class)
                .Include(cc => cc.Semester)
                .Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
                .OrderByDescending(cc => cc.Semester!.StartDate)
                .ToListAsync();

            ViewBag.ActionName = "ManageGrades";
            ViewBag.Title = "Select Class to Manage Grades";
            return View("SelectClass", courseClasses);
        }

        #endregion

 #region Test Management

        // GET: Teacher/SelectClassForTest - Select class to create test
        public async Task<IActionResult> SelectClassForTest()
        {
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null)
            {
                return NotFound();
            }

            var courseClasses = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Class)
                .Include(cc => cc.Semester)
                .Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
                .OrderByDescending(cc => cc.Semester!.StartDate)
                .ToListAsync();

            ViewBag.ActionName = "CreateTest";
            ViewBag.Title = "Select Class to Create Test";
            return View("SelectClass", courseClasses);
        }

      // GET: Teacher/TestsList - List all tests
        public async Task<IActionResult> TestsList()
        {
var user = await _userManager.GetUserAsync(User);
var teacher = await _context.Teachers
.FirstOrDefaultAsync(t => t.UserId == user!.Id);

if (teacher == null)
{
return NotFound();
}

// Get all course classes of teacher
var courseClassIds = await _context.CourseClasses
.Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
.Select(cc => cc.CourseClassId)
.ToListAsync();

// Get all tests
var tests = await _context.OnlineTests
.Include(t => t.CourseClass)
.ThenInclude(cc => cc!.Course)
.Include(t => t.CourseClass)
.ThenInclude(cc => cc!.Class)
.Include(t => t.Creator)
.Include(t => t.Questions)
.Include(t => t.Submissions)
.Where(t => courseClassIds.Contains(t.CourseClassId))
.OrderByDescending(t => t.CreatedDate)
.ToListAsync();

return View(tests);
}

  // GET: Teacher/OnlineTests/5 - List tests of course class
        public async Task<IActionResult> OnlineTests(int? id)
        {
    if (id == null)
   {
              return NotFound();
            }

       var courseClass = await _context.CourseClasses
    .Include(cc => cc.Course)
         .Include(cc => cc.Class)
     .Include(cc => cc.Semester)
    .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

            if (courseClass == null)
            {
           return NotFound();
            }

            // Check permission
            var user = await _userManager.GetUserAsync(User);
      var teacher = await _context.Teachers
.FirstOrDefaultAsync(t => t.UserId == user!.Id);

     if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
       {
            return Forbid();
  }

            var tests = await _context.OnlineTests
 .Include(t => t.Creator)
          .Include(t => t.Questions)
.Include(t => t.Submissions)
      .Where(t => t.CourseClassId == id)
         .OrderByDescending(t => t.CreatedDate)
                .ToListAsync();

        ViewBag.CourseClass = courseClass;
            return View(tests);
    }

        // GET: Teacher/CreateTest/5
        public async Task<IActionResult> CreateTest(int? id)
        {
         if (id == null)
    {
     return NotFound();
         }

            var courseClass = await _context.CourseClasses
     .Include(cc => cc.Course)
         .Include(cc => cc.Class)
       .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

    if (courseClass == null)
 {
 return NotFound();
     }

       // Check permission
       var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
       .FirstOrDefaultAsync(t => t.UserId == user!.Id);

       if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
            {
         return Forbid();
            }

       ViewBag.CourseClass = courseClass;
       return View(new OnlineTest { CourseClassId = id.Value });
        }

        // POST: Teacher/CreateTest
      [HttpPost]
        [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTest(OnlineTest test, IFormFile? assignmentFile, List<QuestionDto>? Questions)
  {
   // Skip validation for fields that will be set in controller
    ModelState.Remove("CreatedBy");
    ModelState.Remove("CreatedDate");
    ModelState.Remove("IsPublished");
    ModelState.Remove("AllowLateSubmission");
    
   // Skip validation for DurationMinutes if not Exam
    if (test.TestType != "Exam")
   {
  ModelState.Remove("DurationMinutes");
    test.DurationMinutes = 0;
    }

    // Get CourseClass information first to use when there's an error
    var courseClass = await _context.CourseClasses
        .Include(cc => cc.Course)
        .Include(cc => cc.Class)
      .FirstOrDefaultAsync(cc => cc.CourseClassId == test.CourseClassId);

    if (courseClass == null)
    {
        return NotFound();
    }

    // Kiểm tra quyền
    var user = await _userManager.GetUserAsync(User);
    var teacher = await _context.Teachers
        .FirstOrDefaultAsync(t => t.UserId == user!.Id);

    if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
    {
        return Forbid();
    }

    // Validate Assignment file
    if (test.TestType == "Assignment" && (assignmentFile == null || assignmentFile.Length == 0))
    {
        ModelState.AddModelError("assignmentFile", "Please upload assignment file!");
 }

    // Validate Quiz questions
    if (test.TestType == "Quiz" && (Questions == null || !Questions.Any()))
    {
        ModelState.AddModelError("Questions", "Please add at least 1 question for Quiz!");
    }

    if (!ModelState.IsValid)
    {
        ViewBag.CourseClass = courseClass;
        // Log errors for debugging
        foreach (var error in ModelState)
        {
            foreach (var err in error.Value.Errors)
            {
                _logger.LogWarning("ModelState Error - {Key}: {Error}", error.Key, err.ErrorMessage);
            }
        }
        TempData["ErrorMessage"] = "An error occurred. Please check the information again.";
        return View(test);
 }

    try
    {
        test.CreatedBy = user!.Id;
        test.CreatedDate = DateTime.Now;
        test.IsPublished = true; // Default: publish immediately
        test.AllowLateSubmission = false; // Default: no late submission
        
        // Set TotalPoints = 10 for Quiz
        if (test.TestType == "Quiz")
        {
            test.TotalPoints = 10;
        }

   // Handle file upload for Assignment
        if (test.TestType == "Assignment" && assignmentFile != null && assignmentFile.Length > 0)
        {
      var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "assignments");
            Directory.CreateDirectory(uploadsFolder);

   var uniqueFileName = $"{Guid.NewGuid()}_{assignmentFile.FileName}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

   using (var fileStream = new FileStream(filePath, FileMode.Create))
       {
   await assignmentFile.CopyToAsync(fileStream);
         }

          // Save file path to Description
         test.Description = $"{test.Description}\n\n[FILE:/uploads/assignments/{uniqueFileName}]";
        }

        _context.OnlineTests.Add(test);
        await _context.SaveChangesAsync();

        // Handle questions for Quiz (inline)
        if (test.TestType == "Quiz" && Questions != null && Questions.Any())
        {
            // Remove old questions if any (avoid duplicates when editing)
            var existingQuestions = await _context.TestQuestions
                .Where(q => q.TestId == test.TestId)
                .ToListAsync();
            if (existingQuestions.Any())
            {
                _context.TestQuestions.RemoveRange(existingQuestions);
                await _context.SaveChangesAsync();
            }

            // Remove duplicates in Questions list (by QuestionText and answers)
            var uniqueQuestions = Questions
                .GroupBy(q => new { q.QuestionText, q.OptionA, q.OptionB, q.OptionC, q.OptionD, q.CorrectAnswer })
                .Select(g => g.First())
                .ToList();

            // Calculate points for each question (total 10 points divided equally)
            var totalPoints = 10;
            var questionCount = uniqueQuestions.Count;
            var basePoints = totalPoints / questionCount; // Base points for each question
            var remainder = totalPoints % questionCount; // Remaining points to distribute to first questions
            
            for (int i = 0; i < uniqueQuestions.Count; i++)
            {
                var q = uniqueQuestions[i];
                // First questions will receive extra points to ensure total = 10
                var points = basePoints + (i < remainder ? 1 : 0);
                
                var question = new TestQuestion
   {
         TestId = test.TestId,
     QuestionText = q.QuestionText,
         OptionA = q.OptionA,
          OptionB = q.OptionB,
        OptionC = q.OptionC,
       OptionD = q.OptionD,
   CorrectAnswer = q.CorrectAnswer,
        Points = points, // Automatically divide points
        QuestionType = "MultipleChoice",
        OrderNumber = i + 1 // Set OrderNumber for sorting
      };
            _context.TestQuestions.Add(question);
  }
       await _context.SaveChangesAsync();
        }

        // Send notification to all students registered for this class
        if (test.IsPublished)
        {
            try
            {
                var registeredStudents = await _context.CourseRegistrations
                    .Include(cr => cr.Student)
                        .ThenInclude(s => s!.User)
                    .Where(cr => cr.CourseClassId == test.CourseClassId 
                        && (cr.Status == "Đã duyệt" || cr.Status == "Approved"))
                    .Select(cr => cr.Student!.User!.Id)
                    .Distinct()
                    .ToListAsync();

                var testTypeName = test.TestType switch
                {
                    "Quiz" => "Quiz",
                    "Assignment" => "Assignment",
                    _ => "Test"
                };

                var message = $"Teacher has created a new {testTypeName}: \"{test.Title}\". " +
                             $"Time: {test.StartTime:MM/dd/yyyy HH:mm} - {test.EndTime:MM/dd/yyyy HH:mm}";

                foreach (var studentUserId in registeredStudents)
                {
                    await _notificationService.SendNotificationAsync(
                        studentUserId,
                        $"New {testTypeName}",
                        message,
                        "Info",
                        $"/Student/MyTests?courseClassId={test.CourseClassId}",
                        user!.Id
                    );
                }

                _logger.LogInformation($"Sent new test notification to {registeredStudents.Count} students");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending new test notification");
            }
        }

        TempData["SuccessMessage"] = "Test created successfully!";
    
  // Redirect to test list
    return RedirectToAction(nameof(OnlineTests), new { id = test.CourseClassId });
}
    catch (Exception ex)
    {
  _logger.LogError(ex, "Error creating test");
  ModelState.AddModelError("", "An error occurred while creating the test!");
     ViewBag.CourseClass = courseClass;
return View(test);
    }
}

   #endregion

  // GET: Teacher/EditTest/5
   public async Task<IActionResult> EditTest(int? id)
{
        if (id == null)
  {
     return NotFound();
   }

   var test = await _context.OnlineTests
      .Include(t => t.CourseClass)
     .ThenInclude(cc => cc!.Course)
     .FirstOrDefaultAsync(t => t.TestId == id);

      if (test == null)
        {
   return NotFound();
    }

        // Check permission
 var user = await _userManager.GetUserAsync(User);
 if (test.CreatedBy != user!.Id)
       {
       return Forbid();
 }

    return View(test);
     }

        // POST: Teacher/EditTest
 [HttpPost]
 [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTest(int id, OnlineTest test)
   {
    if (id != test.TestId)
      {
      return NotFound();
   }

      if (ModelState.IsValid)
 {
    try
   {
      _context.Update(test);
  await _context.SaveChangesAsync();

   TempData["SuccessMessage"] = "Test updated successfully!";
   return RedirectToAction(nameof(OnlineTests), new { id = test.CourseClassId });
     }
  catch (DbUpdateConcurrencyException)
        {
      if (!await TestExists(test.TestId))
   {
 return NotFound();
  }
 throw;
   }
  }

      return View(test);
        }

    // POST: Teacher/DeleteTest
    [HttpPost]
     [ValidateAntiForgeryToken]
  public async Task<IActionResult> DeleteTest(int id)
      {
      var test = await _context.OnlineTests
     .Include(t => t.Submissions)
         .ThenInclude(s => s.Answers)
     .Include(t => t.Questions)
 .FirstOrDefaultAsync(t => t.TestId == id);

         if (test == null)
  {
     return Json(new { success = false, message = "Test not found" });
       }

  // Kiểm tra quyền
  var user = await _userManager.GetUserAsync(User);
       if (test.CreatedBy != user!.Id)
      {
    return Json(new { success = false, message = "No permission to delete this test" });
     }

    try
       {
      // Delete all student answers first
      if (test.Submissions != null && test.Submissions.Any())
      {
          foreach (var submission in test.Submissions)
          {
              if (submission.Answers != null && submission.Answers.Any())
              {
                  _context.StudentAnswers.RemoveRange(submission.Answers);
              }
          }
          // Delete all submissions
          _context.StudentTestSubmissions.RemoveRange(test.Submissions);
      }
      
      // Delete all questions
      if (test.Questions != null && test.Questions.Any())
      {
          _context.TestQuestions.RemoveRange(test.Questions);
      }
      
      // Delete test
      _context.OnlineTests.Remove(test);
       await _context.SaveChangesAsync();

      return Json(new { success = true, message = "Test deleted successfully!" });
        }
        catch (Exception ex)
  {
   _logger.LogError(ex, "Error deleting test");
      return Json(new { success = false, message = "An error occurred while deleting the test" });
      }
   }

   // GET: Teacher/TestSubmissions/5
    public async Task<IActionResult> TestSubmissions(int? id)
        {
     if (id == null)
  {
      return NotFound();
        }

     var test = await _context.OnlineTests
      .Include(t => t.CourseClass)
      .ThenInclude(cc => cc!.Course)
       .Include(t => t.Submissions)
 .ThenInclude(s => s.Student)
  .ThenInclude(st => st!.User)
    .FirstOrDefaultAsync(t => t.TestId == id);

         if (test == null)
   {
       return NotFound();
 }

       // Check permission
      var user = await _userManager.GetUserAsync(User);
 if (test.CreatedBy != user!.Id)
      {
        return Forbid();
     }

    return View(test);
     }

    // GET: Teacher/ViewSubmission/5 - View student submission details
    public async Task<IActionResult> ViewSubmission(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var submission = await _context.StudentTestSubmissions
            .Include(s => s.Test)
                .ThenInclude(t => t!.CourseClass)
                    .ThenInclude(cc => cc!.Course)
            .Include(s => s.Test)
                .ThenInclude(t => t!.Questions)
            .Include(s => s.Student)
                .ThenInclude(st => st!.User)
            .Include(s => s.Answers)
                .ThenInclude(a => a.Question)
            .FirstOrDefaultAsync(s => s.SubmissionId == id);

        if (submission == null)
        {
            return NotFound();
        }

        // Check permission - chỉ giáo viên tạo bài kiểm tra mới được xem
        var user = await _userManager.GetUserAsync(User);
        if (submission.Test!.CreatedBy != user!.Id)
        {
            return Forbid();
        }

        // If TotalScore has no value but has Answers, recalculate score from Answers
        if (!submission.TotalScore.HasValue && submission.Answers != null && submission.Answers.Any())
        {
            int totalScore = submission.Answers.Sum(a => a.PointsEarned);
            submission.TotalScore = totalScore;
            submission.IsGraded = true;
            await _context.SaveChangesAsync();
        }

        return View(submission);
    }



        #region Question Management for Quiz/Exam

 // GET: Teacher/ManageQuestions/5
     public async Task<IActionResult> ManageQuestions(int? id)
  {
if (id == null)
    {
  return NotFound();
  }

    var test = await _context.OnlineTests
         .Include(t => t.CourseClass)
 .ThenInclude(cc => cc!.Course)
 .Include(t => t.Questions)
  .FirstOrDefaultAsync(t => t.TestId == id);

    if (test == null)
    {
  return NotFound();
    }

 // Kiểm tra quyền
     var user = await _userManager.GetUserAsync(User);
    if (test.CreatedBy != user!.Id)
   {
  return Forbid();
   }

   return View(test);
}

        // POST: Teacher/AddQuestion
       [HttpPost]
  [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddQuestion(int testId, string questionText,
  string optionA, string optionB, string optionC, string optionD, string correctAnswer, int points)
   {
      var test = await _context.OnlineTests.FindAsync(testId);
   if (test == null)
  {
   return Json(new { success = false, message = "Test not found" });
   }

    // Kiểm tra quyền
    var user = await _userManager.GetUserAsync(User);
    if (test.CreatedBy != user!.Id)
    {
 return Json(new { success = false, message = "Không có quyền" });
 }

 var question = new TestQuestion
  {
     TestId = testId,
      QuestionText = questionText,
  OptionA = optionA,
      OptionB = optionB,
        OptionC = optionC,
   OptionD = optionD,
      CorrectAnswer = correctAnswer,
   Points = points,
         QuestionType = "MultipleChoice"
   };

     _context.TestQuestions.Add(question);
    await _context.SaveChangesAsync();

return Json(new { success = true, message = "Question added successfully", questionId = question.QuestionId });
        }

    // POST: Teacher/DeleteQuestion
   [HttpPost]
        [ValidateAntiForgeryToken]
  public async Task<IActionResult> DeleteQuestion(int id)
   {
   var question = await _context.TestQuestions
         .Include(q => q.Test)
   .FirstOrDefaultAsync(q => q.QuestionId == id);

   if (question == null)
      {
      return Json(new { success = false, message = "Question not found" });
   }

      // Check permission
   var user = await _userManager.GetUserAsync(User);
    if (question.Test!.CreatedBy != user!.Id)
     {
     return Json(new { success = false, message = "Không có quyền" });
 }

    try
 {
      _context.TestQuestions.Remove(question);
    await _context.SaveChangesAsync();

   return Json(new { success = true, message = "Question deleted successfully!" });
     }
  catch (Exception ex)
    {
      _logger.LogError(ex, "Error deleting question");
  return Json(new { success = false, message = "An error occurred while deleting the question" });
      }
   }

        #endregion

     #region Attendance and Grade Management

      // GET: Teacher/AttendanceList
        public async Task<IActionResult> AttendanceList()
        {
var user = await _userManager.GetUserAsync(User);
var teacher = await _context.Teachers
.FirstOrDefaultAsync(t => t.UserId == user!.Id);

if (teacher == null)
{
return NotFound();
}

var courseClasses = await _context.CourseClasses
.Include(cc => cc.Course)
.Include(cc => cc.Class)
.Include(cc => cc.Semester)
.Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
.OrderBy(cc => cc.Course!.CourseName)
.ToListAsync();

return View(courseClasses);
  }

        // GET: Teacher/Attendance/5 - Take attendance for course class
        public async Task<IActionResult> Attendance(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Class)
                    .ThenInclude(c => c!.Students)
                        .ThenInclude(s => s.User)
                .Include(cc => cc.Semester)
                .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

            if (courseClass == null)
            {
                return NotFound();
            }

            // Check permission
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
            {
                return Forbid();
            }

            // Get list of students registered for this class (approved)
            var registeredStudents = await _context.CourseRegistrations
                .Include(cr => cr.Student)
                    .ThenInclude(s => s!.User)
                .Where(cr => cr.CourseClassId == id 
                    && (cr.Status == "Đã duyệt" || cr.Status == "Approved"))
                .Select(cr => cr.Student!)
                .Distinct()
                .ToListAsync();

            // Combine students from Class and from CourseRegistrations
            var allStudents = new List<Student>();
            
            // Add students from Class (if any)
            if (courseClass.Class?.Students != null)
            {
                allStudents.AddRange(courseClass.Class.Students);
            }
            
            // Add students from CourseRegistrations (remove duplicates)
            foreach (var student in registeredStudents)
            {
                if (!allStudents.Any(s => s.StudentId == student.StudentId))
                {
                    allStudents.Add(student);
                }
            }

            // Assign student list to ViewBag
            ViewBag.Students = allStudents.OrderBy(s => s.StudentCode).ToList();
            ViewBag.CourseClass = courseClass;

            return View();
        }

        // POST: Teacher/SaveAttendance
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAttendance(int courseClassId, DateTime attendanceDate, List<AttendanceData> attendanceData)
        {
            var courseClass = await _context.CourseClasses
                .FirstOrDefaultAsync(cc => cc.CourseClassId == courseClassId);

            if (courseClass == null)
            {
                return Json(new { success = false, message = "Course class not found" });
            }

            // Check permission
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null || courseClass.TeacherId != teacher.TeacherId)
            {
                return Json(new { success = false, message = "No permission to perform this action" });
            }

            // Check if attendance date matches the schedule
            if (!IsValidAttendanceDate(courseClass.Schedule, attendanceDate))
            {
                return Json(new { success = false, message = $"Attendance date does not match the schedule. Schedule: {courseClass.Schedule ?? "Not updated"}" });
            }

            // Check if attendance date is within the study period
            if (courseClass.StartDate.HasValue && attendanceDate.Date < courseClass.StartDate.Value.Date)
            {
                return Json(new { success = false, message = "Attendance date cannot be before the start date" });
            }

            if (courseClass.EndDate.HasValue && attendanceDate.Date > courseClass.EndDate.Value.Date)
            {
                return Json(new { success = false, message = "Attendance date cannot be after the end date" });
            }

            // Check if attendance has been taken for this date
            var existingAttendance = await _context.Attendances
                .Where(a => a.CourseClassId == courseClassId && 
                           a.AttendanceDate.Date == attendanceDate.Date)
                .AnyAsync();

            if (existingAttendance)
            {
                return Json(new { success = false, message = "Attendance has already been taken for this date. Please edit from the attendance list." });
            }

            try
            {
                // Save attendance for each student
                foreach (var data in attendanceData)
                {
                    var attendance = new Attendance
                    {
                        CourseClassId = courseClassId,
                        StudentId = data.StudentId,
                        AttendanceDate = attendanceDate.Date,
                        Status = data.IsPresent ? "Present" : "Unexcused absence",
                        Notes = data.Notes,
                        CreatedDate = DateTime.Now
                    };

                    _context.Attendances.Add(attendance);
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = $"Attendance taken successfully for {attendanceData.Count} students" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving attendance");
                return Json(new { success = false, message = "An error occurred while saving attendance" });
            }
        }

        // Helper method: Check if attendance date matches the schedule
        private bool IsValidAttendanceDate(string? schedule, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(schedule))
            {
                // If there's no schedule, allow attendance on any date
                return true;
            }

            // Parse schedule to get days of week
            // Example: "Monday, Wednesday, Friday (7-9AM)" -> [2, 4, 6]
            var dayOfWeekNumbers = ParseScheduleDays(schedule);
            
            if (dayOfWeekNumbers.Count == 0)
            {
                // Cannot parse, allow attendance
                return true;
            }

            // Get day of week for attendance date (0=Sunday, 1=Monday, ..., 6=Saturday)
            int dayOfWeek = (int)date.DayOfWeek;
            // Convert: 0=Sunday -> 8, 1=Monday -> 2, ..., 6=Saturday -> 7
            if (dayOfWeek == 0) dayOfWeek = 8; // Sunday = 8

            return dayOfWeekNumbers.Contains(dayOfWeek);
        }

        // Helper method: Parse schedule to get days of week
        private List<int> ParseScheduleDays(string schedule)
        {
            var days = new List<int>();
            
            // Remove whitespace and convert to lowercase
            schedule = schedule.ToLower().Trim();
            
            // Find numbers in string (could be Monday, Wednesday, Friday or 2,4,6 or 2 4 6)
            var numbers = System.Text.RegularExpressions.Regex.Matches(schedule, @"\d+")
                .Cast<System.Text.RegularExpressions.Match>()
                .Select(m => int.Parse(m.Value))
                .Where(n => n >= 2 && n <= 8) // Only get numbers from 2-8 (Monday to Sunday)
                .ToList();

            return numbers;
        }

   // GET: Teacher/GradesList
   public async Task<IActionResult> GradesList()
{
var user = await _userManager.GetUserAsync(User);
var teacher = await _context.Teachers
.FirstOrDefaultAsync(t => t.UserId == user!.Id);

if (teacher == null)
{
return NotFound();
}

var courseClasses = await _context.CourseClasses
.Include(cc => cc.Course)
.Include(cc => cc.Class)
.Include(cc => cc.Semester)
.Where(cc => cc.TeacherId == teacher.TeacherId && cc.IsActive)
.OrderBy(cc => cc.Course!.CourseName)
.ToListAsync();

return View(courseClasses);
}

  #endregion

  // DTO class for question data
  public class QuestionDto
{
public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = "MultipleChoice";
    public string? OptionA { get; set; }
 public string? OptionB { get; set; }
   public string? OptionC { get; set; }
public string? OptionD { get; set; }
    public string? CorrectAnswer { get; set; }
   public int Points { get; set; } = 1;
   }

    // DTO class for attendance data
    public class AttendanceData
    {
        public int StudentId { get; set; }
        public bool IsPresent { get; set; }
        public string? Notes { get; set; }
    }

   private async Task<bool> TestExists(int id)
        {
    return await _context.OnlineTests.AnyAsync(t => t.TestId == id);
  }

        // GET: Teacher/MyProfile - Personal profile
        public async Task<IActionResult> MyProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            var teacher = await _context.Teachers
                .Include(t => t.User)
                .Include(t => t.Classes)
                .FirstOrDefaultAsync(t => t.UserId == user!.Id);

            if (teacher == null)
            {
                return NotFound();
            }

            return View(teacher);
        }
    }
}
