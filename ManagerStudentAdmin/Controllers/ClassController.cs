using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.ViewModels;
using ManagerStudentAdmin.Services;

namespace ManagerStudentAdmin.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClassController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ClassController> _logger;
        private readonly IValidationService _validationService;

        public ClassController(
            ApplicationDbContext context,
            ILogger<ClassController> logger,
            IValidationService validationService)
        {
            _context = context;
            _logger = logger;
            _validationService = validationService;
        }

        // GET: Class
        public async Task<IActionResult> Index()
        {
            var classes = await _context.Classes
                .Include(c => c.ClassTeacher)
                    .ThenInclude(t => t!.User)
                .Include(c => c.Students)
                .OrderBy(c => c.ClassName)
                .ToListAsync();

            var studentCounts = new Dictionary<int, int>();

            if (classes.Any())
            {
                var classIds = classes.Select(c => c.ClassId).ToList();

                var registeredStudents = await _context.CourseRegistrations
                    .Include(cr => cr.CourseClass)
                    .Where(cr => cr.Status == "Đã duyệt" && cr.CourseClass != null && classIds.Contains(cr.CourseClass.ClassId))
                    .Select(cr => new { cr.StudentId, ClassId = cr.CourseClass!.ClassId })
                    .ToListAsync();

                var registrationLookup = registeredStudents
                    .GroupBy(x => x.ClassId)
                    .ToDictionary(
                        g => g.Key,
                        g => g.Select(x => x.StudentId).Distinct().ToList());

                foreach (var classItem in classes)
                {
                    var directIds = classItem.Students?.Select(s => s.StudentId) ?? Enumerable.Empty<int>();
                    if (registrationLookup.TryGetValue(classItem.ClassId, out var registeredIds))
                    {
                        studentCounts[classItem.ClassId] = directIds.Union(registeredIds).Distinct().Count();
                    }
                    else
                    {
                        studentCounts[classItem.ClassId] = directIds.Distinct().Count();
                    }
                }
            }

            ViewBag.StudentCounts = studentCounts;

            return View(classes);
        }

        // GET: Class/Create
        public async Task<IActionResult> Create()
        {
            await LoadViewBagData();
            return View();
        }

        // POST: Class/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Class classModel)
        {
            // Normalize TeacherId: Convert 0, empty, or invalid values to null since TeacherId is nullable
            // Handle empty string from dropdown (when user selects "-- Select Homeroom Teacher (optional) --")
            // Also handle case where form submits empty string which might not bind correctly
            if (!classModel.TeacherId.HasValue || classModel.TeacherId.Value <= 0)
            {
                classModel.TeacherId = null;
            }
            
            // Clear ModelState error for TeacherId if it was set to null (since it's optional)
            if (classModel.TeacherId == null && ModelState.ContainsKey("TeacherId"))
            {
                var teacherIdState = ModelState["TeacherId"];
                if (teacherIdState != null && teacherIdState.Errors.Count > 0)
                {
                    // Only clear if the error is about invalid value, not about required
                    var errorsToRemove = teacherIdState.Errors
                        .Where(e => e.ErrorMessage.Contains("không hợp lệ") || 
                                   e.ErrorMessage.Contains("không tồn tại") ||
                                   e.ErrorMessage.Contains("không có thông tin"))
                        .ToList();
                    foreach (var error in errorsToRemove)
                    {
                        teacherIdState.Errors.Remove(error);
                    }
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Kiểm tra mã lớp trùng
                    if (!string.IsNullOrWhiteSpace(classModel.ClassCode) && 
                        await _context.Classes.AnyAsync(c => c.ClassCode == classModel.ClassCode))
                    {
                        ModelState.AddModelError("ClassCode", "Mã lớp đã tồn tại");
                        await LoadViewBagData();
                        return View(classModel);
                    }

                    // Validate TeacherId if provided - MUST validate before creating entity
                    if (classModel.TeacherId.HasValue && classModel.TeacherId.Value > 0)
                    {
                        // Verify teacher exists and is valid
                        var teacher = await _context.Teachers
                            .Include(t => t.User)
                            .FirstOrDefaultAsync(t => t.TeacherId == classModel.TeacherId.Value);
                        
                        if (teacher == null)
                        {
                            _logger.LogWarning("Attempted to create class with non-existent TeacherId: {TeacherId}", classModel.TeacherId.Value);
                            ModelState.AddModelError("TeacherId", 
                                $"Giáo viên với ID {classModel.TeacherId.Value} không tồn tại trong hệ thống. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            await LoadViewBagData();
                            return View(classModel);
                        }

                        // Check if teacher has a valid User (required for foreign key)
                        if (teacher.User == null || string.IsNullOrEmpty(teacher.UserId))
                        {
                            _logger.LogWarning("Attempted to create class with teacher without User: {TeacherId}", classModel.TeacherId.Value);
                            ModelState.AddModelError("TeacherId", 
                                $"Giáo viên {teacher.TeacherCode} không có thông tin người dùng hợp lệ. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            await LoadViewBagData();
                            return View(classModel);
                        }

                        // Check if teacher is active/valid
                        if (teacher.Status != null && 
                            (teacher.Status.Contains("nghỉ") || 
                             teacher.Status.Contains("xóa") || 
                             teacher.Status.Contains("deleted")))
                        {
                            _logger.LogWarning("Attempted to create class with inactive teacher: {TeacherId}, Status: {Status}", 
                                classModel.TeacherId.Value, teacher.Status);
                            ModelState.AddModelError("TeacherId", 
                                $"Giáo viên {teacher.TeacherCode} không còn hoạt động (Trạng thái: {teacher.Status}). Vui lòng chọn lại giáo viên khác.");
                            await LoadViewBagData();
                            return View(classModel);
                        }

                        _logger.LogInformation("Creating class with valid TeacherId: {TeacherId}, TeacherCode: {TeacherCode}, UserId: {UserId}", 
                            teacher.TeacherId, teacher.TeacherCode, teacher.UserId);
                    }
                    else
                    {
                        // Ensure TeacherId is null if not provided or is 0
                        classModel.TeacherId = null;
                        _logger.LogInformation("Creating class without homeroom teacher (TeacherId is null)");
                    }

                    // Ensure TeacherId is properly set (null if not provided)
                    var newClass = new Class
                    {
                        ClassCode = classModel.ClassCode,
                        ClassName = classModel.ClassName,
                        TeacherId = classModel.TeacherId, // Will be null if not provided
                        CourseYear = classModel.CourseYear,
                        IsActive = classModel.IsActive
                    };

                    _context.Classes.Add(newClass);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Đã thêm lớp {newClass.ClassName} thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Error creating class. ClassCode: {ClassCode}, TeacherId: {TeacherId}, Exception: {ExceptionMessage}, InnerException: {InnerException}", 
                        classModel.ClassCode, classModel.TeacherId, ex.Message, ex.InnerException?.Message ?? "None");
                    
                    // Log full exception details for debugging
                    var fullException = ex.ToString();
                    _logger.LogError("Full exception details: {FullException}", fullException);
                    
                    // Check if it's a foreign key violation
                    var innerException = ex.InnerException;
                    var isForeignKeyError = false;
                    var errorDetails = new List<string>();
                    
                    while (innerException != null)
                    {
                        var errorMessage = innerException.Message ?? "";
                        errorDetails.Add(errorMessage);
                        
                        if (errorMessage.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase) || 
                            errorMessage.Contains("INSERT statement conflicted", StringComparison.OrdinalIgnoreCase) ||
                            errorMessage.Contains("The INSERT statement conflicted", StringComparison.OrdinalIgnoreCase) ||
                            errorMessage.Contains("referential integrity", StringComparison.OrdinalIgnoreCase))
                        {
                            isForeignKeyError = true;
                            _logger.LogWarning("Foreign key error detected: {ErrorMessage}", errorMessage);
                        }
                        innerException = innerException.InnerException;
                    }
                    
                    _logger.LogWarning("All error messages: {ErrorDetails}", string.Join(" | ", errorDetails));
                    
                    if (isForeignKeyError)
                    {
                        if (classModel.TeacherId.HasValue && classModel.TeacherId.Value > 0)
                        {
                            // Verify teacher still exists (might have been deleted between validation and save)
                            var teacherExists = await _context.Teachers
                                .AnyAsync(t => t.TeacherId == classModel.TeacherId.Value && t.User != null);
                            
                            if (!teacherExists)
                            {
                                ModelState.AddModelError("TeacherId", 
                                    $"Không thể tạo lớp do lỗi ràng buộc khóa ngoại. Giáo viên với ID {classModel.TeacherId.Value} không tồn tại hoặc đã bị xóa. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            }
                            else
                            {
                                ModelState.AddModelError("TeacherId", 
                                    $"Không thể tạo lớp do lỗi ràng buộc khóa ngoại với giáo viên ID {classModel.TeacherId.Value}. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            }
                        }
                        else
                        {
                            ModelState.AddModelError("", 
                                "Không thể tạo lớp do lỗi ràng buộc dữ liệu. Vui lòng kiểm tra lại thông tin và thử lại.");
                        }
                    }
                    else
                    {
                        // Other database errors
                        ModelState.AddModelError("", 
                            $"Đã xảy ra lỗi khi tạo lớp. Vui lòng kiểm tra lại thông tin và thử lại. Chi tiết: {ex.Message}");
                    }
                    
                    await LoadViewBagData();
                    return View(classModel);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error creating class");
                    ModelState.AddModelError("", "Đã xảy ra lỗi không mong đợi khi tạo lớp. Vui lòng thử lại.");
                    await LoadViewBagData();
                    return View(classModel);
                }
            }

            await LoadViewBagData();
            return View(classModel);
        }

        // GET: Class/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var classModel = await _context.Classes.FindAsync(id);
            if (classModel == null)
            {
                return NotFound();
            }

            await LoadViewBagData();
            return View(classModel);
        }

        // POST: Class/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Class classModel)
        {
            if (id != classModel.ClassId)
            {
                return NotFound();
            }

            // Normalize TeacherId: Convert 0, empty, or invalid values to null since TeacherId is nullable
            // Handle empty string from dropdown (when user selects "-- Select Homeroom Teacher (optional) --")
            // Also handle case where form submits empty string which might not bind correctly
            if (!classModel.TeacherId.HasValue || classModel.TeacherId.Value <= 0)
            {
                classModel.TeacherId = null;
            }
            
            // Clear ModelState error for TeacherId if it was set to null (since it's optional)
            if (classModel.TeacherId == null && ModelState.ContainsKey("TeacherId"))
            {
                var teacherIdState = ModelState["TeacherId"];
                if (teacherIdState != null && teacherIdState.Errors.Count > 0)
                {
                    // Only clear if the error is about invalid value, not about required
                    var errorsToRemove = teacherIdState.Errors
                        .Where(e => e.ErrorMessage.Contains("không hợp lệ") || 
                                   e.ErrorMessage.Contains("không tồn tại") ||
                                   e.ErrorMessage.Contains("không có thông tin"))
                        .ToList();
                    foreach (var error in errorsToRemove)
                    {
                        teacherIdState.Errors.Remove(error);
                    }
                }
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Kiểm tra mã lớp trùng (trừ chính nó)
                    if (await _context.Classes.AnyAsync(c => c.ClassCode == classModel.ClassCode && c.ClassId != id))
                    {
                        ModelState.AddModelError("ClassCode", "Mã lớp đã tồn tại");
                        await LoadViewBagData();
                        return View(classModel);
                    }

                    // Validate TeacherId if provided - MUST validate before updating entity
                    if (classModel.TeacherId.HasValue && classModel.TeacherId.Value > 0)
                    {
                        // Verify teacher exists and is valid
                        var teacher = await _context.Teachers
                            .Include(t => t.User)
                            .FirstOrDefaultAsync(t => t.TeacherId == classModel.TeacherId.Value);
                        
                        if (teacher == null)
                        {
                            _logger.LogWarning("Attempted to update class with non-existent TeacherId: {TeacherId}", classModel.TeacherId.Value);
                            ModelState.AddModelError("TeacherId", 
                                $"Giáo viên với ID {classModel.TeacherId.Value} không tồn tại trong hệ thống. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            await LoadViewBagData();
                            // Reload the class model for the view
                            var existingClassForView = await _context.Classes.FindAsync(id);
                            if (existingClassForView != null)
                            {
                                classModel = existingClassForView;
                            }
                            return View(classModel);
                        }

                        // Check if teacher has a valid User (required for foreign key)
                        if (teacher.User == null || string.IsNullOrEmpty(teacher.UserId))
                        {
                            _logger.LogWarning("Attempted to update class with teacher without User: {TeacherId}", classModel.TeacherId.Value);
                            ModelState.AddModelError("TeacherId", 
                                $"Giáo viên {teacher.TeacherCode} không có thông tin người dùng hợp lệ. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            await LoadViewBagData();
                            var existingClassForView = await _context.Classes.FindAsync(id);
                            if (existingClassForView != null)
                            {
                                classModel = existingClassForView;
                            }
                            return View(classModel);
                        }

                        // Check if teacher is active/valid
                        if (teacher.Status != null && 
                            (teacher.Status.Contains("nghỉ") || 
                             teacher.Status.Contains("xóa") || 
                             teacher.Status.Contains("deleted")))
                        {
                            _logger.LogWarning("Attempted to update class with inactive teacher: {TeacherId}, Status: {Status}", 
                                classModel.TeacherId.Value, teacher.Status);
                            ModelState.AddModelError("TeacherId", 
                                $"Giáo viên {teacher.TeacherCode} không còn hoạt động (Trạng thái: {teacher.Status}). Vui lòng chọn lại giáo viên khác.");
                            await LoadViewBagData();
                            var existingClassForView = await _context.Classes.FindAsync(id);
                            if (existingClassForView != null)
                            {
                                classModel = existingClassForView;
                            }
                            return View(classModel);
                        }

                        _logger.LogInformation("Updating class with valid TeacherId: {TeacherId}, TeacherCode: {TeacherCode}, UserId: {UserId}", 
                            teacher.TeacherId, teacher.TeacherCode, teacher.UserId);
                    }
                    else
                    {
                        // Ensure TeacherId is null if not provided or is 0
                        classModel.TeacherId = null;
                        _logger.LogInformation("Updating class without homeroom teacher (TeacherId is null)");
                    }

                    // Load existing entity from database to avoid foreign key issues
                    var existingClass = await _context.Classes.FindAsync(id);
                    if (existingClass == null)
                    {
                        return NotFound();
                    }

                    // Only update properties that exist in the current model
                    existingClass.ClassCode = classModel.ClassCode;
                    existingClass.ClassName = classModel.ClassName;
                    existingClass.TeacherId = classModel.TeacherId; // Will be null if not provided
                    existingClass.CourseYear = classModel.CourseYear;
                    existingClass.IsActive = classModel.IsActive;

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"Đã cập nhật lớp {classModel.ClassName} thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await ClassExists(classModel.ClassId))
                    {
                        return NotFound();
                    }
                    throw;
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Error updating class. ClassId: {ClassId}, TeacherId: {TeacherId}, Exception: {ExceptionMessage}", 
                        id, classModel.TeacherId, ex.Message);
                    
                    // Check if it's a foreign key violation
                    var innerException = ex.InnerException;
                    var isForeignKeyError = false;
                    
                    while (innerException != null)
                    {
                        var errorMessage = innerException.Message ?? "";
                        if (errorMessage.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase) || 
                            errorMessage.Contains("UPDATE statement conflicted", StringComparison.OrdinalIgnoreCase) ||
                            errorMessage.Contains("The UPDATE statement conflicted", StringComparison.OrdinalIgnoreCase) ||
                            errorMessage.Contains("referential integrity", StringComparison.OrdinalIgnoreCase))
                        {
                            isForeignKeyError = true;
                            break;
                        }
                        innerException = innerException.InnerException;
                    }
                    
                    if (isForeignKeyError)
                    {
                        if (classModel.TeacherId.HasValue && classModel.TeacherId.Value > 0)
                        {
                            // Verify teacher still exists (might have been deleted between validation and save)
                            var teacherExists = await _context.Teachers
                                .AnyAsync(t => t.TeacherId == classModel.TeacherId.Value && t.User != null);
                            
                            if (!teacherExists)
                            {
                                ModelState.AddModelError("TeacherId", 
                                    $"Không thể cập nhật lớp do lỗi ràng buộc khóa ngoại. Giáo viên với ID {classModel.TeacherId.Value} không tồn tại hoặc đã bị xóa. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            }
                            else
                            {
                                ModelState.AddModelError("TeacherId", 
                                    $"Không thể cập nhật lớp do lỗi ràng buộc khóa ngoại với giáo viên ID {classModel.TeacherId.Value}. Vui lòng chọn lại giáo viên khác hoặc để trống.");
                            }
                        }
                        else
                        {
                            ModelState.AddModelError("", 
                                "Không thể cập nhật lớp do lỗi ràng buộc dữ liệu. Vui lòng kiểm tra lại thông tin và thử lại.");
                        }
                    }
                    else
                    {
                        // Other database errors
                        ModelState.AddModelError("", 
                            $"Đã xảy ra lỗi khi cập nhật lớp. Vui lòng kiểm tra lại thông tin và thử lại. Chi tiết: {ex.Message}");
                    }
                    
                    // Reload the class model for the view
                    var existingClassForView = await _context.Classes.FindAsync(id);
                    if (existingClassForView != null)
                    {
                        classModel = existingClassForView;
                    }
                    
                    await LoadViewBagData();
                    return View(classModel);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error updating class");
                    ModelState.AddModelError("", "Đã xảy ra lỗi không mong đợi khi cập nhật lớp. Vui lòng thử lại.");
                    await LoadViewBagData();
                    return View(classModel);
                }
            }

            await LoadViewBagData();
            return View(classModel);
        }

        // GET: Class/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var classModel = await _context.Classes
                .Include(c => c.ClassTeacher)
                    .ThenInclude(t => t!.User)
                .Include(c => c.Students)
                    .ThenInclude(s => s.User)
                .FirstOrDefaultAsync(c => c.ClassId == id);

            if (classModel == null)
            {
                return NotFound();
            }

            var studentLookup = new Dictionary<int, ClassStudentViewModel>();

            var directStudents = classModel.Students?.ToList() ?? new List<Student>();
            foreach (var student in directStudents)
            {
                studentLookup[student.StudentId] = new ClassStudentViewModel
                {
                    Student = student,
                    Status = student.Status ?? "Chưa cập nhật"
                };
            }

            var registeredStudents = await _context.CourseRegistrations
                .Include(cr => cr.CourseClass)
                .Include(cr => cr.Student)!
                    .ThenInclude(s => s.User)
                .Where(cr => cr.Status == "Đã duyệt"
                    && cr.CourseClass != null
                    && cr.CourseClass.ClassId == classModel.ClassId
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
                    Status = entry.Status ?? "Chưa cập nhật"
                };
            }

            var allStudents = studentLookup.Values
                .OrderBy(s => s.Student.StudentCode)
                .ToList();

            ViewBag.StudentList = allStudents;

            return View(classModel);
        }

        // POST: Class/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var classModel = await _context.Classes
                .Include(c => c.Students)
                .Include(c => c.CourseClasses)
                .FirstOrDefaultAsync(c => c.ClassId == id);

            if (classModel == null)
            {
                return Json(new { success = false, message = "Không tìm thấy lớp" });
            }

            // Kiểm tra có sinh viên không
            if (classModel.Students != null && classModel.Students.Any())
            {
                return Json(new
                {
                    success = false,
                    message = $"Không thể xóa lớp {classModel.ClassName} vì đang có {classModel.Students.Count} sinh viên"
                });
            }

            // Kiểm tra có lớp môn học không
            if (classModel.CourseClasses != null && classModel.CourseClasses.Any())
            {
                return Json(new
                {
                    success = false,
                    message = $"Không thể xóa lớp {classModel.ClassName} vì đang có {classModel.CourseClasses.Count} lớp môn học liên quan"
                });
            }

            try
            {
                _context.Classes.Remove(classModel);
                await _context.SaveChangesAsync();

                return Json(new
                {
                    success = true,
                    message = $"Đã xóa lớp {classModel.ClassName} thành công!"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting class");
                return Json(new
                {
                    success = false,
                    message = "Có lỗi xảy ra khi xóa lớp"
                });
            }
        }

        private async Task LoadViewBagData()
        {
            try
            {
                // Load ALL teachers with Include User - NO FILTER for now to debug
                // We'll filter invalid ones later if needed
                var teachers = await _context.Teachers
                    .Include(t => t.User)
                    .OrderBy(t => t.TeacherCode)
                    .ToListAsync();

                _logger.LogInformation("Loaded {Count} teachers for dropdown (ALL teachers, no filter)", teachers.Count);
                
                if (teachers.Any())
                {
                    _logger.LogInformation("Teachers with User: {WithUserCount}, Without User: {WithoutUserCount}", 
                        teachers.Count(t => t.User != null),
                        teachers.Count(t => t.User == null));
                    
                    var teacherIds = string.Join(", ", teachers.Select(t => t.TeacherId));
                    _logger.LogInformation("Available teacher IDs: {TeacherIds}", teacherIds);
                    
                    // Log first few teacher details for debugging
                    foreach (var teacher in teachers.Take(10))
                    {
                        _logger.LogInformation("Teacher ID: {Id}, Code: {Code}, UserId: {UserId}, HasUser: {HasUser}, FullName: {FullName}", 
                            teacher.TeacherId, 
                            teacher.TeacherCode, 
                            teacher.UserId, 
                            teacher.User != null,
                            teacher.User?.FullName ?? "N/A");
                    }
                }
                else
                {
                    _logger.LogWarning("No teachers found in database at all!");
                }

                ViewBag.Teachers = teachers;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading ViewBag data: {ErrorMessage}, StackTrace: {StackTrace}", 
                    ex.Message, ex.StackTrace);
                
                // Fallback: try simpler query without Include
                try
                {
                    var simpleTeachers = await _context.Teachers
                        .OrderBy(t => t.TeacherCode)
                        .ToListAsync();
                    
                    _logger.LogInformation("Fallback (without Include): Loaded {Count} teachers", simpleTeachers.Count);
                    ViewBag.Teachers = simpleTeachers;
                }
                catch (Exception fallbackEx)
                {
                    _logger.LogError(fallbackEx, "Error in fallback loading ViewBag data");
                    ViewBag.Teachers = new List<Teacher>();
                }
            }
        }

        private async Task<bool> ClassExists(int id)
        {
            return await _context.Classes.AnyAsync(c => c.ClassId == id);
        }

        // GET: Class/CheckTeacher/{id} - Debug action to check teacher in database
        [HttpGet]
        public async Task<IActionResult> CheckTeacher(int id)
        {
            try
            {
                var teacher = await _context.Teachers
                    .Include(t => t.User)
                    .FirstOrDefaultAsync(t => t.TeacherId == id);

                if (teacher == null)
                {
                    return Json(new
                    {
                        exists = false,
                        message = $"Teacher với ID {id} không tồn tại trong database"
                    });
                }

                var hasUser = teacher.User != null;
                var userId = teacher.UserId;
                var userExists = false;

                if (!string.IsNullOrEmpty(userId))
                {
                    userExists = await _context.Users.AnyAsync(u => u.Id == userId);
                }

                return Json(new
                {
                    exists = true,
                    teacherId = teacher.TeacherId,
                    teacherCode = teacher.TeacherCode,
                    userId = userId,
                    hasUser = hasUser,
                    userExists = userExists,
                    status = teacher.Status,
                    isValid = hasUser && userExists && !string.IsNullOrEmpty(userId),
                    message = hasUser && userExists && !string.IsNullOrEmpty(userId)
                        ? $"Teacher {teacher.TeacherCode} (ID: {id}) hợp lệ"
                        : $"Teacher {teacher.TeacherCode} (ID: {id}) không hợp lệ: HasUser={hasUser}, UserExists={userExists}, UserId={userId ?? "null"}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking teacher ID {TeacherId}", id);
                return Json(new
                {
                    error = true,
                    message = $"Lỗi khi kiểm tra teacher: {ex.Message}"
                });
            }
        }
    }
}
