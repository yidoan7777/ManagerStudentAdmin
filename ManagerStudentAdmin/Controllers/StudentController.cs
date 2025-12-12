using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Controllers
{
    /// <summary>
    /// Controller for Students - View grades, schedule
    /// </summary>
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
    private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<StudentController> _logger;

   public StudentController(
  ApplicationDbContext context,
     UserManager<ApplicationUser> userManager,
       ILogger<StudentController> logger)
      {
            _context = context;
      _userManager = userManager;
     _logger = logger;
        }

   // GET: Student/Index - Dashboard
public async Task<IActionResult> Index()
   {
  var user = await _userManager.GetUserAsync(User);
    var student = await _context.Students
        .Include(s => s.Class)
   .FirstOrDefaultAsync(s => s.UserId == user!.Id);

 if (student == null)
            {
           return NotFound("Student information not found.");
}

   // If no official class, get class from registered course classes
            if (student.Class == null)
            {
                var registeredCourseClass = await _context.CourseRegistrations
                    .Include(cr => cr.CourseClass)
                        .ThenInclude(cc => cc!.Class)
                    .Where(cr => cr.StudentId == student.StudentId 
                        && (cr.Status == "Đã duyệt" || cr.Status == "Approved"))
                    .Select(cr => cr.CourseClass!.Class)
                    .FirstOrDefaultAsync();

                if (registeredCourseClass != null)
                {
                    ViewBag.RegisteredClassName = registeredCourseClass.ClassName;
                }
            }

            // Get study statistics
            var myCourses = await _context.CourseRegistrations
                .Include(cr => cr.CourseClass)
                    .ThenInclude(cc => cc!.Course)
                .Where(cr => cr.StudentId == student.StudentId && cr.Status == "Đã duyệt")
                .ToListAsync();

            var totalCredits = myCourses.Sum(cr => cr.CourseClass?.Course?.Credits ?? 0);
            var currentSemesterCourses = myCourses.Where(cr => cr.CourseClass?.Semester?.IsActive == true).Count();

            // Calculate GPA
            var grades = await _context.Grades
                .Include(g => g.CourseClass)
                    .ThenInclude(cc => cc!.Course)
                .Where(g => g.StudentId == student.StudentId && g.AverageScore.HasValue)
                .ToListAsync();

            decimal totalGradePoints = 0;
            decimal totalCreditsForGPA = 0;
            foreach (var grade in grades)
            {
                if (grade.AverageScore.HasValue && grade.CourseClass?.Course != null)
                {
                    totalCreditsForGPA += grade.CourseClass.Course.Credits;
                    totalGradePoints += grade.AverageScore.Value * grade.CourseClass.Course.Credits;
                }
            }
            var gpa = totalCreditsForGPA > 0 ? Math.Round(totalGradePoints / totalCreditsForGPA, 2) : 0;

            // Get upcoming tests (within next 7 days)
            var courseClassIds = myCourses.Select(cr => cr.CourseClassId).ToList();
            var now = DateTime.Now;
            var upcomingTests = await _context.OnlineTests
                .Include(t => t.CourseClass)
                    .ThenInclude(cc => cc!.Course)
                .Include(t => t.Submissions.Where(s => s.StudentId == student.StudentId))
                .Where(t => courseClassIds.Contains(t.CourseClassId) 
                    && t.IsPublished 
                    && t.StartTime >= now 
                    && t.StartTime <= now.AddDays(7))
                .OrderBy(t => t.StartTime)
                .Take(5)
                .ToListAsync();

            // Check and notify about tests expiring soon (within next 24 hours)
            var expiringTests = await _context.OnlineTests
                .Include(t => t.CourseClass)
                    .ThenInclude(cc => cc!.Course)
                .Where(t => courseClassIds.Contains(t.CourseClassId)
                    && t.IsPublished
                    && t.EndTime > now
                    && t.EndTime <= now.AddHours(24)
                    && !t.Submissions.Any(s => s.StudentId == student.StudentId))
                .ToListAsync();

            // Send notification for tests expiring soon (only once per day)
            foreach (var test in expiringTests)
            {
                var existingNotification = await _context.Notifications
                    .Where(n => n.UserId == user!.Id
                        && n.Title.Contains("Test expiring soon")
                        && n.Message.Contains(test.Title)
                        && n.CreatedDate.Date == now.Date)
                    .FirstOrDefaultAsync();

                if (existingNotification == null)
                {
                    var timeRemaining = test.EndTime - now;
                    var hoursRemaining = (int)timeRemaining.TotalHours;
                    var minutesRemaining = (int)timeRemaining.TotalMinutes % 60;

                    var timeText = hoursRemaining > 0 
                        ? $"{hoursRemaining} hours {minutesRemaining} minutes" 
                        : $"{minutesRemaining} minutes";

                    var notification = new Notification
                    {
                        UserId = user!.Id,
                        Title = "Test expiring soon",
                        Message = $"Test \"{test.Title}\" will expire in {timeText}. Please complete it soon!",
                        Type = "Warning",
                        Link = $"/Student/MyTests?courseClassId={test.CourseClassId}",
                        CreatedDate = now,
                        IsRead = false
                    };

                    _context.Notifications.Add(notification);
                }
            }

            if (expiringTests.Any())
            {
                await _context.SaveChangesAsync();
            }

            // Get new materials (5 latest materials)
            var recentMaterials = await _context.CourseMaterials
                .Include(m => m.CourseClass)
                    .ThenInclude(cc => cc!.Course)
                .Include(m => m.Uploader)
                .Where(m => courseClassIds.Contains(m.CourseClassId) && m.IsActive)
                .OrderByDescending(m => m.UploadDate)
                .Take(5)
                .ToListAsync();

            // Get new notifications (5 latest notifications)
            var recentNotifications = await _context.Notifications
                .Where(n => n.UserId == user!.Id)
                .OrderByDescending(n => n.CreatedDate)
                .Take(5)
                .ToListAsync();

            // Get today's schedule
            var today = DateTime.Now.Date;
            var todaySchedule = await _context.CourseClasses
                .Include(cc => cc.Course)
                .Include(cc => cc.Semester)
                .Where(cc => courseClassIds.Contains(cc.CourseClassId) 
                    && cc.IsActive 
                    && cc.Semester!.IsActive
                    && !string.IsNullOrEmpty(cc.Schedule))
                .ToListAsync();

            ViewBag.Student = student;
            ViewBag.TotalCourses = myCourses.Count;
            ViewBag.TotalCredits = totalCredits;
            ViewBag.CurrentSemesterCourses = currentSemesterCourses;
            ViewBag.GPA = gpa;
            ViewBag.UpcomingTests = upcomingTests;
            ViewBag.RecentMaterials = recentMaterials;
            ViewBag.RecentNotifications = recentNotifications;
            ViewBag.TodaySchedule = todaySchedule;
            ViewBag.Now = now;
            
    return View();
      }

   // GET: Student/MyProfile - Personal information
public async Task<IActionResult> MyProfile()
     {
      var user = await _userManager.GetUserAsync(User);
    var student = await _context.Students
          .Include(s => s.User)
  .Include(s => s.Class)
   .FirstOrDefaultAsync(s => s.UserId == user!.Id);

 if (student == null)
 {
  return NotFound();
      }

            // If no official class, get class from registered course classes
            if (student.Class == null)
            {
                var registeredClass = await _context.CourseRegistrations
                    .Include(cr => cr.CourseClass)
                        .ThenInclude(cc => cc!.Class)
                    .Where(cr => cr.StudentId == student.StudentId 
                        && (cr.Status == "Đã duyệt" || cr.Status == "Approved"))
                    .Select(cr => cr.CourseClass!.Class)
                    .FirstOrDefaultAsync();
                
                if (registeredClass != null)
                {
                    ViewBag.RegisteredClassName = registeredClass.ClassName;
                }
            }

  return View(student);
 }

  // GET: Student/MyGrades - View grades
      public async Task<IActionResult> MyGrades(int? classId, int? semesterId, int? courseId)
    {
    var user = await _userManager.GetUserAsync(User);
    var student = await _context.Students
        .Include(s => s.Class)
      .FirstOrDefaultAsync(s => s.UserId == user!.Id);

    if (student == null)
    {
        return NotFound();
    }

    // Get list of classes from official class and classes from registered courses
    var classes = new List<Class>();
    if (student.Class != null)
    {
        classes.Add(student.Class);
    }
    
    // Get classes from CourseRegistrations (classes where student has registered for courses)
    var registeredClasses = await _context.CourseRegistrations
        .Include(cr => cr.CourseClass)
            .ThenInclude(cc => cc!.Class)
        .Where(cr => cr.StudentId == student.StudentId && cr.Status == "Đã duyệt")
        .Select(cr => cr.CourseClass!.Class)
        .Where(c => c != null)
        .Distinct()
        .ToListAsync();
    
    // Add classes from CourseRegistrations to list (if not already present)
    foreach (var cls in registeredClasses)
    {
        if (cls != null && !classes.Any(c => c.ClassId == cls.ClassId))
        {
            classes.Add(cls);
        }
    }
    
    ViewBag.Classes = classes;

    // Get list of semesters
    var semesters = await _context.Semesters
        .OrderByDescending(s => s.StartDate)
     .ToListAsync();
    ViewBag.Semesters = semesters;

    // Filter by class, semester and course
    var gradesQuery = _context.Grades
        .Include(g => g.CourseClass)
        .ThenInclude(cc => cc!.Course)
        .Include(g => g.CourseClass)
        .ThenInclude(cc => cc!.Semester)
        .Include(g => g.CourseClass)
  .ThenInclude(cc => cc!.Class)
        .Where(g => g.StudentId == student.StudentId);

    // Filter by class (if selected)
    if (classId.HasValue)
    {
  gradesQuery = gradesQuery.Where(g => g.CourseClass!.ClassId == classId.Value);
 }

    // Filter by semester (if selected)
    if (semesterId.HasValue)
    {
        gradesQuery = gradesQuery.Where(g => g.CourseClass!.SemesterId == semesterId.Value);
    }

    // Filter by course (if selected)
    if (courseId.HasValue)
    {
        gradesQuery = gradesQuery.Where(g => g.CourseClass!.CourseId == courseId.Value);
}

    var grades = await gradesQuery
.OrderByDescending(g => g.CourseClass!.Semester!.StartDate)
        .ThenBy(g => g.CourseClass!.Course!.CourseName)
        .ToListAsync();

    // Get list of CourseId from CourseRegistrations and Grades
    var courseIdsFromRegistrations = await _context.CourseRegistrations
        .Include(cr => cr.CourseClass)
        .Where(cr => cr.StudentId == student.StudentId && cr.Status == "Đã duyệt")
        .Select(cr => new { CourseId = cr.CourseClass!.CourseId, ClassId = cr.CourseClass!.ClassId, SemesterId = cr.CourseClass!.SemesterId })
        .ToListAsync();

    var courseIdsFromGrades = await _context.Grades
        .Include(g => g.CourseClass)
        .Where(g => g.StudentId == student.StudentId)
        .Select(g => new { CourseId = g.CourseClass!.CourseId, ClassId = g.CourseClass!.ClassId, SemesterId = g.CourseClass!.SemesterId })
        .ToListAsync();

    // Combine and filter by class and semester
    var allCourseIds = courseIdsFromRegistrations
        .Union(courseIdsFromGrades)
        .Where(x => 
            (!classId.HasValue || x.ClassId == classId.Value) &&
            (!semesterId.HasValue || x.SemesterId == semesterId.Value))
        .Select(x => x.CourseId)
        .Distinct()
        .ToList();

    // Get list of Courses from CourseId
    var courses = await _context.Courses
        .Where(c => allCourseIds.Contains(c.CourseId))
        .OrderBy(c => c.CourseName)
        .ToListAsync();

    ViewBag.Courses = courses;

    // Calculate GPA (only for filtered courses)
    decimal totalCredits = 0;
    decimal totalGradePoints = 0;

    foreach (var grade in grades)
    {
        if (grade.AverageScore.HasValue && grade.CourseClass?.Course != null)
        {
     totalCredits += grade.CourseClass.Course.Credits;
     totalGradePoints += grade.AverageScore.Value * grade.CourseClass.Course.Credits;
        }
}

    ViewBag.GPA = totalCredits > 0 ? Math.Round(totalGradePoints / totalCredits, 2) : 0;
    ViewBag.SelectedClassId = classId ?? student.ClassId;
    ViewBag.SelectedSemesterId = semesterId;
    ViewBag.SelectedCourseId = courseId;

    return View(grades);
    }

    // GET: Student/MySchedule - Study schedule
public async Task<IActionResult> MySchedule()
{
    var user = await _userManager.GetUserAsync(User);
    if (user == null)
    {
        TempData["ErrorMessage"] = "User information not found.";
        return View(new List<CourseClass>());
    }

    var student = await _context.Students
      .Include(s => s.Class)
        .FirstOrDefaultAsync(s => s.UserId == user.Id);

    if (student == null)
    {
   TempData["ErrorMessage"] = "Student information not found.";
        return View(new List<CourseClass>());
    }

    // Get current semester - first try active semester, then most recent semester
    var currentSemester = await _context.Semesters
        .Where(s => s.IsActive && s.StartDate <= DateTime.Now && s.EndDate >= DateTime.Now)
        .FirstOrDefaultAsync();

    // If no active semester, get the most recent semester (by start date)
    if (currentSemester == null)
    {
        currentSemester = await _context.Semesters
            .OrderByDescending(s => s.StartDate)
            .FirstOrDefaultAsync();
    }

    var schedule = new List<CourseClass>();

    // Get courses assigned to class (if student has a class)
    if (student.ClassId.HasValue)
    {
        var classScheduleQuery = _context.CourseClasses
            .Include(cc => cc.Course)
            .Include(cc => cc.Teacher)
            .ThenInclude(t => t!.User)
            .Include(cc => cc.Semester)
            .Where(cc => cc.ClassId == student.ClassId && cc.IsActive);

        // If we have a semester, filter by it; otherwise get all active courses for the class
        if (currentSemester != null)
        {
            classScheduleQuery = classScheduleQuery.Where(cc => cc.SemesterId == currentSemester.SemesterId);
        }

        var classSchedule = await classScheduleQuery.ToListAsync();
        schedule.AddRange(classSchedule);
    }

    // Get courses student has registered individually (approved)
    var registeredCourseClassIds = await _context.CourseRegistrations
        .Where(cr => cr.StudentId == student.StudentId 
            && cr.Status == "Đã duyệt")
        .Select(cr => cr.CourseClassId)
        .ToListAsync();

    if (registeredCourseClassIds.Any())
    {
        var registeredScheduleQuery = _context.CourseClasses
            .Include(cc => cc.Course)
            .Include(cc => cc.Teacher)
            .ThenInclude(t => t!.User)
            .Include(cc => cc.Semester)
            .Where(cc => registeredCourseClassIds.Contains(cc.CourseClassId) && cc.IsActive);

        // If we have a semester, filter by it; otherwise get all registered courses
        if (currentSemester != null)
        {
            registeredScheduleQuery = registeredScheduleQuery.Where(cc => cc.SemesterId == currentSemester.SemesterId);
        }

        var registeredSchedule = await registeredScheduleQuery.ToListAsync();

        // Add courses not already in list (avoid duplicates)
        foreach (var course in registeredSchedule)
        {
            if (!schedule.Any(s => s.CourseClassId == course.CourseClassId))
            {
                schedule.Add(course);
            }
        }
    }

    // Sort by course name
    schedule = schedule.OrderBy(s => s.Course?.CourseName).ToList();

    ViewBag.CurrentSemester = currentSemester;
    
    if (currentSemester == null)
    {
        TempData["InfoMessage"] = "There is currently no active semester. Displaying all registered courses.";
    }

    return View(schedule);
}

      #region Study Materials

      // GET: Student/MyMaterials - List of study materials
public async Task<IActionResult> MyMaterials()
{
    var user = await _userManager.GetUserAsync(User);
    var student = await _context.Students
        .Include(s => s.Class)
 .FirstOrDefaultAsync(s => s.UserId == user!.Id);

    if (student == null)
    {
        TempData["ErrorMessage"] = "Student information not found.";
        return View(new List<CourseMaterial>());
    }

    // Get materials from registered courses (if no official class)
    var courseClassIds = new List<int>();
    
    if (student.ClassId != null)
    {
        // Get materials from official class
        courseClassIds = await _context.CourseClasses
            .Where(cc => cc.ClassId == student.ClassId && cc.IsActive)
            .Select(cc => cc.CourseClassId)
            .ToListAsync();
    }
    
    // Get materials from registered courses
    var registeredCourseClassIds = await _context.CourseRegistrations
        .Where(cr => cr.StudentId == student.StudentId && cr.Status == "Đã duyệt")
        .Select(cr => cr.CourseClassId)
        .ToListAsync();
    
    courseClassIds = courseClassIds.Union(registeredCourseClassIds).Distinct().ToList();
    
    if (!courseClassIds.Any())
    {
        return View(new List<CourseMaterial>());
    }

    // Get all materials from those courses
    var materials = await _context.CourseMaterials
        .Include(m => m.CourseClass)
        .ThenInclude(cc => cc!.Course)
        .Include(m => m.CourseClass)
        .ThenInclude(cc => cc!.Semester)
        .Include(m => m.Uploader)
     .Where(m => courseClassIds.Contains(m.CourseClassId) && m.IsActive)
        .OrderByDescending(m => m.UploadDate)
      .ToListAsync();

    return View(materials);
}

        // GET: Student/CourseMaterials/5 - Materials of specific course
        public async Task<IActionResult> CourseMaterials(int? id)
        {
         if (id == null)
            {
        return NotFound();
            }

     var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
       .Include(s => s.Class)
             .FirstOrDefaultAsync(s => s.UserId == user!.Id);

         if (student == null)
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

     // Check if student belongs to this class
            if (courseClass.ClassId != student.ClassId)
     {
       return Forbid();
         }

   var materials = await _context.CourseMaterials
         .Include(m => m.Uploader)
    .Where(m => m.CourseClassId == id && m.IsActive)
      .OrderByDescending(m => m.UploadDate)
 .ToListAsync();

            ViewBag.CourseClass = courseClass;
  return View(materials);
   }

        // POST: Student/DownloadMaterial/5
        [HttpPost]
     public async Task<IActionResult> DownloadMaterial(int id)
        {
            var material = await _context.CourseMaterials.FindAsync(id);
         
          if (material == null)
            {
                return NotFound();
       }

            // Increment download count
        material.DownloadCount++;
            await _context.SaveChangesAsync();

     return Json(new { success = true, filePath = material.FilePath });
        }

        #endregion

#region Tests

   // GET: Student/MyTests - List of tests
     public async Task<IActionResult> MyTests()
    {
  var user = await _userManager.GetUserAsync(User);
 var student = await _context.Students
     .Include(s => s.Class)
        .FirstOrDefaultAsync(s => s.UserId == user!.Id);

    if (student == null)
    {
        TempData["ErrorMessage"] = "Student information not found.";
        return View(new List<OnlineTest>());
    }

    // Get CourseClassId from official class and registered courses
    var courseClassIds = new List<int>();
    
    if (student.ClassId != null)
    {
        // Get from official class
        var classCourseClassIds = await _context.CourseClasses
            .Where(cc => cc.ClassId == student.ClassId && cc.IsActive)
            .Select(cc => cc.CourseClassId)
            .ToListAsync();
        courseClassIds.AddRange(classCourseClassIds);
    }
    
    // Get from registered courses
    var registeredCourseClassIds = await _context.CourseRegistrations
        .Where(cr => cr.StudentId == student.StudentId && cr.Status == "Đã duyệt")
        .Select(cr => cr.CourseClassId)
        .ToListAsync();
    
    courseClassIds = courseClassIds.Union(registeredCourseClassIds).Distinct().ToList();
    
    if (!courseClassIds.Any())
    {
        return View(new List<OnlineTest>());
    }

    // Get all tests
    var tests = await _context.OnlineTests
.Include(t => t.CourseClass)
        .ThenInclude(cc => cc!.Course)
        .Include(t => t.CourseClass)
        .ThenInclude(cc => cc!.Semester)
        .Include(t => t.Questions)
    .Include(t => t.Submissions.Where(s => s.StudentId == student.StudentId))
.Where(t => courseClassIds.Contains(t.CourseClassId) && t.IsPublished)
 .OrderByDescending(t => t.StartTime)
        .ToListAsync();

    ViewBag.StudentId = student.StudentId;
    ViewBag.Now = DateTime.Now;
    return View(tests);
  }

        // GET: Student/TakeTest/5 - Take test
        public async Task<IActionResult> TakeTest(int? id)
        {
          if (id == null)
        {
                return NotFound();
            }

            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
           .FirstOrDefaultAsync(s => s.UserId == user!.Id);

         if (student == null)
 {
    return NotFound();
            }

     var test = await _context.OnlineTests
        .Include(t => t.CourseClass)
    .ThenInclude(cc => cc!.Course)
          .FirstOrDefaultAsync(t => t.TestId == id);

            if (test != null)
            {
                // Load questions separately and remove duplicates
                var questions = await _context.TestQuestions
                    .Where(q => q.TestId == test.TestId)
                    .OrderBy(q => q.OrderNumber)
                    .ThenBy(q => q.QuestionId)
                    .GroupBy(q => q.QuestionId)
                    .Select(g => g.First())
                    .ToListAsync();
                
                test.Questions = questions;
            }

     if (test == null || !test.IsPublished)
            {
  return NotFound();
            }

     // Check time
       var now = DateTime.Now;
            if (now < test.StartTime)
            {
         TempData["ErrorMessage"] = "Test has not started yet!";
        return RedirectToAction(nameof(MyTests));
    }

    if (now > test.EndTime && !test.AllowLateSubmission)
            {
     TempData["ErrorMessage"] = "Test has ended!";
          return RedirectToAction(nameof(MyTests));
         }

   // Check if already submitted
            var existingSubmission = await _context.StudentTestSubmissions
    .FirstOrDefaultAsync(s => s.TestId == id && s.StudentId == student.StudentId);

    if (existingSubmission != null)
            {
    TempData["InfoMessage"] = "You have already submitted this test!";
      return RedirectToAction(nameof(ViewSubmission), new { id = existingSubmission.SubmissionId });
        }

      ViewBag.Student = student;
        ViewBag.Now = now;
            return View(test);
        }

        // POST: Student/SubmitTest
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitTest(int testId, Dictionary<int, string> answers, IFormFile? submissionFile)
      {
            var user = await _userManager.GetUserAsync(User);
     var student = await _context.Students
       .FirstOrDefaultAsync(s => s.UserId == user!.Id);

    if (student == null)
{
return NotFound();
     }

    var test = await _context.OnlineTests
     .Include(t => t.Questions)
      .FirstOrDefaultAsync(t => t.TestId == testId);

     if (test == null)
    {
         return NotFound();
      }

       // Check if already submitted
            var existingSubmission = await _context.StudentTestSubmissions
        .FirstOrDefaultAsync(s => s.TestId == testId && s.StudentId == student.StudentId);

if (existingSubmission != null)
   {
     TempData["ErrorMessage"] = "You have already submitted this test!";
        return RedirectToAction(nameof(MyTests));
 }

       // Create submission
     var submission = new StudentTestSubmission
        {
          TestId = testId,
    StudentId = student.StudentId,
SubmissionTime = DateTime.Now,
  StartTime = DateTime.Now,
  IsGraded = false,
  IsLate = DateTime.Now > test.EndTime
    };

      // Handle file upload for Assignment  
  if (test.TestType == "Assignment" && submissionFile != null && submissionFile.Length > 0)
   {
          var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "submissions");
 Directory.CreateDirectory(uploadsFolder);

     var uniqueFileName = $"{Guid.NewGuid()}_{submissionFile.FileName}";
           var filePath = Path.Combine(uploadsFolder, uniqueFileName);

     using (var fileStream = new FileStream(filePath, FileMode.Create))
    {
       await submissionFile.CopyToAsync(fileStream);
 }

       // Save to TeacherComment temporarily (or could add SubmissionFilePath property)
    submission.TeacherComment = $"[FILE:/uploads/submissions/{uniqueFileName}]";
            }

            _context.StudentTestSubmissions.Add(submission);
 await _context.SaveChangesAsync();

      // Save answers for Quiz/Exam
 if ((test.TestType == "Quiz" || test.TestType == "Exam") && answers != null)
  {
   int totalScore = 0;
          
    foreach (var answer in answers)
  {
 var question = test.Questions.FirstOrDefault(q => q.QuestionId == answer.Key);
       if (question != null)
    {
      var studentAnswer = new StudentAnswer
      {
  SubmissionId = submission.SubmissionId,
     QuestionId = answer.Key,
          SelectedOption = answer.Value,
     IsCorrect = answer.Value == question.CorrectAnswer,
        PointsEarned = answer.Value == question.CorrectAnswer ? question.Points : 0
  };

       totalScore += studentAnswer.PointsEarned;
   _context.StudentAnswers.Add(studentAnswer);
      }
     }

  submission.TotalScore = totalScore;
      submission.IsGraded = true; // Auto-grade for multiple choice
   await _context.SaveChangesAsync();
       }

 TempData["SuccessMessage"] = "Submission successful!";
   return RedirectToAction(nameof(ViewSubmission), new { id = submission.SubmissionId });
 }

        // GET: Student/ViewSubmission/5
        public async Task<IActionResult> ViewSubmission(int? id)
   {
  if (id == null)
       {
      return NotFound();
    }

     var user = await _userManager.GetUserAsync(User);
   var student = await _context.Students
     .FirstOrDefaultAsync(s => s.UserId == user!.Id);

    if (student == null)
        {
   return NotFound();
  }

   var submission = await _context.StudentTestSubmissions
   .Include(s => s.Test)
   .ThenInclude(t => t!.CourseClass)
      .ThenInclude(cc => cc!.Course)
       .Include(s => s.Test)
  .ThenInclude(t => t!.Questions)
    .Include(s => s.Answers)
        .ThenInclude(a => a.Question)
       .FirstOrDefaultAsync(s => s.SubmissionId == id);

 if (submission == null || submission.StudentId != student.StudentId)
   {
   return Forbid();
         }

   return View(submission);
    }

#endregion

      #region Course Registration

        // GET: Student/RegisterCourses - List of courses available for registration
  public async Task<IActionResult> RegisterCourses(int? semesterId)
{
   var user = await _userManager.GetUserAsync(User);
  var student = await _context.Students
        .Include(s => s.Class)
  .FirstOrDefaultAsync(s => s.UserId == user!.Id);

    if (student == null)
    {
        return NotFound();
    }

    // Get list of semesters open for registration or upcoming
    var semesters = await _context.Semesters
   .Where(s => s.IsActive && s.EndDate >= DateTime.Now)
     .OrderBy(s => s.StartDate)
        .ToListAsync();

    ViewBag.Semesters = semesters;

    // If no semester selected, get current or upcoming semester
    if (!semesterId.HasValue && semesters.Any())
    {
   var currentSemester = semesters.FirstOrDefault(s => s.StartDate <= DateTime.Now && s.EndDate >= DateTime.Now);
     semesterId = currentSemester?.SemesterId ?? semesters.First().SemesterId;
  }

    ViewBag.SelectedSemesterId = semesterId;

    if (!semesterId.HasValue)
    {
        TempData["InfoMessage"] = "There are currently no semesters open for registration.";
        return View(new List<CourseClass>());
    }

    // Get student's ClassId
    var studentClassId = student.ClassId;

    // Get list of courses student has registered or is studying (exclude cancelled/rejected)
    var registeredCourseClassIds = await _context.CourseRegistrations
        .Where(cr => cr.StudentId == student.StudentId 
            && (cr.Status == "Đã duyệt" || cr.Status == "Approved" 
                || cr.Status == "Đang chờ" || cr.Status == "Pending")
            && cr.Status != "Đã hủy" && cr.Status != "Cancelled"
            && cr.Status != "Từ chối" && cr.Status != "Rejected")
        .Select(cr => cr.CourseClassId)
        .ToListAsync();

    // Get list of courses that have grades (completed)
    var completedCourseIds = await _context.Grades
        .Where(g => g.StudentId == student.StudentId)
        .Select(g => g.CourseClass!.CourseId)
        .Distinct()
        .ToListAsync();

    // Get courses in selected semester
    var coursesQuery = _context.CourseClasses
        .Include(cc => cc.Course)
        .Include(cc => cc.Teacher)
            .ThenInclude(t => t!.User)
        .Include(cc => cc.Semester)
        .Include(cc => cc.Class)
        .Where(cc => cc.SemesterId == semesterId.Value && cc.IsActive);

    // If student has a class, prioritize showing courses of that class, but still show other courses
    // If no class, show all courses in the semester
    var allCourses = await coursesQuery.ToListAsync();

    // Filter out courses not registered AND not completed
    var availableCourses = allCourses
        .Where(cc => !registeredCourseClassIds.Contains(cc.CourseClassId) 
            && !completedCourseIds.Contains(cc.CourseId))
        .OrderByDescending(cc => cc.ClassId == studentClassId) // Prioritize courses of student's class
        .ThenBy(cc => cc.Course!.CourseName)
        .ToList();

    // If student has no class, show message but still allow viewing courses
    if (!studentClassId.HasValue)
    {
        // Only set message if not already set
        if (TempData["InfoMessage"] == null)
        {
            if (availableCourses.Any())
            {
                TempData["InfoMessage"] = "You have not been assigned to a class. You can view available courses, but please contact the administrator to be assigned to a class before registering.";
            }
            else
            {
                TempData["InfoMessage"] = "You have not been assigned to a class. Please contact the administrator to be assigned to a class before registering for courses.";
            }
        }
    }

    ViewBag.RegisteredCourseClassIds = registeredCourseClassIds;
    ViewBag.Student = student;

    return View(availableCourses);
}

        // POST: Student/RegisterForCourse
        [HttpPost]
      [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterForCourse(int courseClassId)
        {
    var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
     .FirstOrDefaultAsync(s => s.UserId == user!.Id);

    if (student == null)
   {
      return Json(new { success = false, message = "Student information not found." });
   }

    // Check if course exists
var courseClass = await _context.CourseClasses
        .Include(cc => cc.Course)
    .Include(cc => cc.Semester)
     .FirstOrDefaultAsync(cc => cc.CourseClassId == courseClassId);

    if (courseClass == null || !courseClass.IsActive)
            {
       return Json(new { success = false, message = "Course does not exist or is closed." });
        }

          // Check if semester is still open for registration
   if (courseClass.Semester!.EndDate < DateTime.Now)
          {
       return Json(new { success = false, message = "This semester has ended." });
        }

        // Check if already registered
        var existingRegistration = await _context.CourseRegistrations
            .FirstOrDefaultAsync(cr => cr.StudentId == student.StudentId 
       && cr.CourseClassId == courseClassId);

  if (existingRegistration != null)
   {
  if (existingRegistration.Status == "Đã hủy" || existingRegistration.Status == "Từ chối" || existingRegistration.Status == "Cancelled" || existingRegistration.Status == "Rejected")
       {
  // Allow re-registration - AUTO APPROVE
        existingRegistration.Status = "Đã duyệt";
   existingRegistration.RegistrationDate = DateTime.Now;
      existingRegistration.ApprovedDate = DateTime.Now;
existingRegistration.ApprovedBy = user!.Id;
  _context.Update(existingRegistration);
}
else
   {
           return Json(new { success = false, message = "You have already registered for this course." });
     }
       }
   else
        {
   // Create new registration - AUTO APPROVE
    var registration = new CourseRegistration
{
    StudentId = student.StudentId,
      CourseClassId = courseClassId,
    RegistrationDate = DateTime.Now,
        Status = "Đã duyệt",
  ApprovedDate = DateTime.Now,
          ApprovedBy = user!.Id
      };

 _context.CourseRegistrations.Add(registration);
  }

  try
   {
       await _context.SaveChangesAsync();
       return Json(new { success = true, message = "Course registration successful!" });
         }
 catch (Exception ex)
        {
_logger.LogError(ex, "Error registering for course");
  return Json(new { success = false, message = "An error occurred while registering for the course." });
      }
        }

        // GET: Student/MyCourses - My courses (approved and currently studying)
    public async Task<IActionResult> MyCourses()
     {
            var user = await _userManager.GetUserAsync(User);
          var student = await _context.Students
      .Include(s => s.Class)
      .FirstOrDefaultAsync(s => s.UserId == user!.Id);

          if (student == null)
        {
  return NotFound();
       }

     // Get approved courses (currently studying) - only courses that student has registered and been approved
     var myCourses = await _context.CourseRegistrations
        .Include(cr => cr.CourseClass)
      .ThenInclude(cc => cc!.Course)
        .Include(cr => cr.CourseClass)
             .ThenInclude(cc => cc!.Semester)
             .Include(cr => cr.CourseClass)
  .ThenInclude(cc => cc!.Teacher)
         .ThenInclude(t => t!.User)
        .Include(cr => cr.CourseClass)
             .ThenInclude(cc => cc!.Class)
         .Include(cr => cr.Approver)
    .Where(cr => cr.StudentId == student.StudentId 
        && (cr.Status == "Đã duyệt" || cr.Status == "Approved"))
         .OrderByDescending(cr => cr.CourseClass!.Semester!.StartDate)
        .ThenBy(cr => cr.CourseClass!.Course!.CourseName)
        .ToListAsync();

            // Get grade data, materials and tests for each course
            var courseClassIds = myCourses.Select(cr => cr.CourseClassId).ToList();
            
            // Get grades
            var grades = await _context.Grades
                .Include(g => g.CourseClass)
                .Where(g => g.StudentId == student.StudentId && courseClassIds.Contains(g.CourseClassId))
                .ToListAsync();
            
            // Get materials
            var materials = await _context.CourseMaterials
                .Include(m => m.Uploader)
                .Where(m => courseClassIds.Contains(m.CourseClassId) && m.IsActive)
                .OrderByDescending(m => m.UploadDate)
                .ToListAsync();
            
            // Get tests
            var tests = await _context.OnlineTests
                .Include(t => t.Questions)
                .Include(t => t.Submissions.Where(s => s.StudentId == student.StudentId))
                .Where(t => courseClassIds.Contains(t.CourseClassId) && t.IsPublished)
                .OrderByDescending(t => t.StartTime)
                .ToListAsync();

            ViewBag.Student = student;
            ViewBag.Grades = grades;
            ViewBag.Materials = materials;
            ViewBag.Tests = tests;
            ViewBag.Now = DateTime.Now;
            
            return View(myCourses);
   }

        // GET: Student/MyRegistrations - List of registered classes (all statuses)
    public async Task<IActionResult> MyRegistrations()
     {
            var user = await _userManager.GetUserAsync(User);
          var student = await _context.Students
      .FirstOrDefaultAsync(s => s.UserId == user!.Id);

          if (student == null)
        {
  return NotFound();
       }

     var registrations = await _context.CourseRegistrations
        .Include(cr => cr.CourseClass)
            .ThenInclude(cc => cc!.Course)
        .Include(cr => cr.CourseClass)
            .ThenInclude(cc => cc!.Semester)
        .Include(cr => cr.CourseClass)
            .ThenInclude(cc => cc!.Teacher)
                .ThenInclude(t => t!.User)
        .Include(cr => cr.CourseClass)
            .ThenInclude(cc => cc!.Class)
        .Include(cr => cr.Approver)
        .Where(cr => cr.StudentId == student.StudentId)
        .OrderByDescending(cr => cr.RegistrationDate)
        .ToListAsync();

            return View(registrations);
   }

        // GET: Student/CourseClassDetails/5 - Course class details
    public async Task<IActionResult> CourseClassDetails(int? id)
     {
            if (id == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
          var student = await _context.Students
      .FirstOrDefaultAsync(s => s.UserId == user!.Id);

          if (student == null)
        {
  return NotFound();
       }

            // Check if student has registered for this class
            var registration = await _context.CourseRegistrations
                .FirstOrDefaultAsync(cr => cr.StudentId == student.StudentId && cr.CourseClassId == id);

            if (registration == null)
            {
                TempData["ErrorMessage"] = "You have not registered for this class.";
                return RedirectToAction(nameof(MyRegistrations));
            }

            var courseClass = await _context.CourseClasses
        .Include(cc => cc.Course)
      .Include(cc => cc.Class)
        .Include(cc => cc.Semester)
             .Include(cc => cc.Teacher)
  .ThenInclude(t => t!.User)
        .Include(cc => cc.CourseMaterials)
        .Include(cc => cc.OnlineTests)
       .FirstOrDefaultAsync(cc => cc.CourseClassId == id);

            // Load CourseRegistrations separately to avoid shadow property issues
            if (courseClass != null)
            {
                var registrationsCount = await _context.CourseRegistrations
                    .CountAsync(cr => cr.CourseClassId == id 
                        && (cr.Status == "Đã duyệt" || cr.Status == "Approved"));
                ViewBag.RegistrationsCount = registrationsCount;
            }

            if (courseClass == null) return NotFound();

            ViewBag.Student = student;
            ViewBag.Registration = registration;
            return View(courseClass);
   }

     // POST: Student/CancelRegistration/5
  [HttpPost]
        [ValidateAntiForgeryToken]
   public async Task<IActionResult> CancelRegistration(int id)
     {
       var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
      .FirstOrDefaultAsync(s => s.UserId == user!.Id);

     if (student == null)
  {
                return Json(new { success = false, message = "Student information not found." });
     }

       var registration = await _context.CourseRegistrations
       .Include(cr => cr.CourseClass)
        .ThenInclude(cc => cc!.Semester)
        .FirstOrDefaultAsync(cr => cr.RegistrationId == id && cr.StudentId == student.StudentId);

       if (registration == null)
      {
           return Json(new { success = false, message = "Registration not found." });
            }

            // Only allow cancellation if pending or approved and within deadline
   if (registration.Status != "Pending" && registration.Status != "Approved" 
                && registration.Status != "Đang chờ" && registration.Status != "Đã duyệt")
            {
   return Json(new { success = false, message = "This registration cannot be cancelled." });
            }

    // Check time (can cancel within 1 week after semester starts)
            if (registration.CourseClass?.Semester?.StartDate != null)
            {
             var cancellationDeadline = registration.CourseClass.Semester.StartDate.AddDays(7);
    if (DateTime.Now > cancellationDeadline)
     {
                return Json(new { success = false, message = "Registration cancellation deadline has passed (1 week after semester starts)." });
         }
       }

  registration.Status = "Cancelled";
            _context.Update(registration);

  try
   {
       await _context.SaveChangesAsync();
        return Json(new { success = true, message = "Registration cancelled successfully." });
            }
          catch (Exception ex)
          {
                _logger.LogError(ex, "Error canceling registration");
       return Json(new { success = false, message = "An error occurred while cancelling registration." });
        }
        }

    #endregion

        #region Personal Profile

        // GET: Student/EditProfile
        public async Task<IActionResult> EditProfile()
        {
      var user = await _userManager.GetUserAsync(User);
     var student = await _context.Students
          .Include(s => s.User)
    .Include(s => s.Class)
   .FirstOrDefaultAsync(s => s.UserId == user!.Id);

if (student == null)
       {
    return NotFound();
 }

            // If no official class, get class from registered course classes
            if (student.Class == null)
            {
                var registeredClass = await _context.CourseRegistrations
                    .Include(cr => cr.CourseClass)
                        .ThenInclude(cc => cc!.Class)
                    .Where(cr => cr.StudentId == student.StudentId 
                        && (cr.Status == "Đã duyệt" || cr.Status == "Approved"))
                    .Select(cr => cr.CourseClass!.Class)
                    .FirstOrDefaultAsync();
                
                if (registeredClass != null)
                {
                    ViewBag.RegisteredClassName = registeredClass.ClassName;
                }
            }

            return View(student);
  }

      // POST: Student/EditProfile
  [HttpPost]
  [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(Student model, IFormFile? avatarFile)
        {
  var user = await _userManager.GetUserAsync(User);
       var student = await _context.Students
         .Include(s => s.User)
    .FirstOrDefaultAsync(s => s.UserId == user!.Id);

     if (student == null)
  {
      return NotFound();
          }

            try
            {
        // Update ApplicationUser information
 if (user != null)
      {
        user.PhoneNumber = model.User?.PhoneNumber;
     user.Address = model.User?.Address;
           user.Province = model.User?.Province;

          // Handle avatar upload
     if (avatarFile != null && avatarFile.Length > 0)
        {
       var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "avatars");
            Directory.CreateDirectory(uploadsFolder);

     var uniqueFileName = $"{Guid.NewGuid()}_{avatarFile.FileName}";
  var filePath = Path.Combine(uploadsFolder, uniqueFileName);

       using (var fileStream = new FileStream(filePath, FileMode.Create))
         {
      await avatarFile.CopyToAsync(fileStream);
    }

            user.Avatar = $"/uploads/avatars/{uniqueFileName}";
           }

       await _userManager.UpdateAsync(user);
     }

          // Update Student information
      student.DateOfBirth = model.DateOfBirth;
      student.Gender = model.Gender;

     _context.Update(student);
  await _context.SaveChangesAsync();

         TempData["SuccessMessage"] = "Profile updated successfully!";
     return RedirectToAction(nameof(MyProfile));
            }
     catch (Exception ex)
            {
       _logger.LogError(ex, "Error updating profile");
    ModelState.AddModelError("", "An error occurred while updating profile!");
        return View(model);
            }
     }

     #endregion
    }
}
