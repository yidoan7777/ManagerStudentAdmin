using ManagerStudentAdmin.Data;
using ManagerStudentAdmin.Models;
using Microsoft.EntityFrameworkCore;

namespace ManagerStudentAdmin.Services
{
    /// <summary>
    /// Service kiểm tra điều kiện trước khi tạo/sửa dữ liệu
    /// TRÌNH TỰ BẮT BUỘC: Ngành → Lớp → Môn học → Học kỳ → Lớp môn học → Đăng ký
    /// </summary>
    public class ValidationService : IValidationService
    {
        private readonly ApplicationDbContext _context;

        public ValidationService(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Kiểm tra có thể tạo Lớp không (luôn cho phép - không cần Major)
        /// </summary>
        public async Task<(bool isValid, string message)> CanCreateClass()
        {
            // Không cần kiểm tra Major nữa
            return await Task.FromResult((true, string.Empty));
        }

        /// <summary>
        /// Kiểm tra có thể tạo Môn học không (luôn cho phép)
        /// </summary>
        public async Task<(bool isValid, string message)> CanCreateCourse()
        {
            return await Task.FromResult((true, string.Empty));
        }

        /// <summary>
        /// Kiểm tra có thể tạo Lớp môn học không
        /// Phải có: Lớp + Môn học + Học kỳ
        /// </summary>
        public async Task<(bool isValid, string message)> CanCreateCourseClass()
        {
            // 1. Kiểm tra có Lớp
            var hasClasses = await _context.Classes.AnyAsync(c => c.IsActive);
            if (!hasClasses)
            {
                return (false, "⚠️ Chưa có Lớp học nào!\n📍 Tạo Lớp học trước (Menu: Quản lý Lớp học).");
            }

            // 2. Kiểm tra có Môn học
            var hasCourses = await _context.Courses.AnyAsync();
            if (!hasCourses)
            {
                return (false, "⚠️ Chưa có Môn học nào!\n📍 Tạo Môn học trước (Menu: Quản lý Môn học).");
            }

            // 3. Kiểm tra có Học kỳ
            var hasSemesters = await _context.Semesters.AnyAsync(s => s.IsActive);
            if (!hasSemesters)
            {
                return (false, "⚠️ Chưa có Học kỳ nào!\n📍 Tạo Học kỳ trước (Menu: Quản lý Học kỳ).");
            }

            return (true, "✅ Đủ điều kiện tạo Lớp môn học!");
        }

        /// <summary>
        /// Kiểm tra học sinh có Lớp chưa (trước khi vào trang đăng ký)
        /// </summary>
        public async Task<(bool isValid, string message)> ValidateStudentForRegistration(int studentId)
        {
            var student = await _context.Students
                .Include(s => s.Class)
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            if (student == null)
            {
                return (false, "❌ Không tìm thấy thông tin sinh viên!");
            }

            // Kiểm tra có Lớp chưa
            if (student.ClassId == null || student.Class == null)
            {
                return (false, "⚠️ Bạn chưa được phân Lớp!\n" +
                                "📋 Vui lòng liên hệ Phòng Đào tạo để được phân Lớp trước khi đăng ký môn.");
            }

            return (true, $"✅ Sinh viên: {student.Class.ClassName}");
        }

        /// <summary>
        /// Kiểm tra sinh viên có thể đăng ký môn cụ thể không
        /// </summary>
        public async Task<(bool isValid, string message)> CanStudentRegisterCourse(int studentId, int courseClassId)
        {
            // 1. Kiểm tra sinh viên có Lớp chưa
            var studentCheck = await ValidateStudentForRegistration(studentId);
            if (!studentCheck.isValid)
            {
                return studentCheck;
            }

            var student = await _context.Students
                .Include(s => s.Class)
                .FirstOrDefaultAsync(s => s.StudentId == studentId);

            // 2. Kiểm tra lớp môn học tồn tại
            var courseClass = await _context.CourseClasses
                .Include(cc => cc.Semester)
                .Include(cc => cc.Course)
                .Include(cc => cc.Class)
                .FirstOrDefaultAsync(cc => cc.CourseClassId == courseClassId && cc.IsActive);

            if (courseClass == null)
            {
                return (false, "❌ Lớp môn học không tồn tại hoặc đã đóng!");
            }

            // 3. Kiểm tra học kỳ còn mở đăng ký
            if (courseClass.Semester == null || !courseClass.Semester.IsActive)
            {
                return (false, "❌ Học kỳ này đã đóng!");
            }

            if (DateTime.Now > courseClass.Semester.EndDate)
            {
                return (false, "❌ Học kỳ này đã kết thúc!");
            }

            // 4. Kiểm tra đã đăng ký chưa
            var existingRegistration = await _context.CourseRegistrations
                .FirstOrDefaultAsync(cr => cr.StudentId == studentId
                                           && cr.CourseClassId == courseClassId
                                           && (cr.Status == "Đã duyệt" || cr.Status == "Đang chờ"));

            if (existingRegistration != null)
            {
                return (false, "⚠️ Bạn đã đăng ký môn học này rồi!");
            }

            // 5. Kiểm tra đã hoàn thành môn này chưa
            var hasCompleted = await _context.Grades
                .AnyAsync(g => g.StudentId == studentId
                                && g.CourseClass!.CourseId == courseClass.CourseId
                                && g.AverageScore.HasValue);

            if (hasCompleted)
            {
                return (false, "✅ Bạn đã hoàn thành môn học này rồi!");
            }

            // 6. Kiểm tra số lượng tín chỉ đã đăng ký trong học kỳ (tối đa 24 TC)
            var registeredCredits = await _context.CourseRegistrations
                .Include(cr => cr.CourseClass)
                .ThenInclude(cc => cc!.Course)
                .Where(cr => cr.StudentId == studentId
                              && cr.Status == "Đã duyệt"
                              && cr.CourseClass!.SemesterId == courseClass.SemesterId)
                .SumAsync(cr => cr.CourseClass!.Course!.Credits);

            var newCourseCredits = courseClass.Course?.Credits ?? 0;
            if (registeredCredits + newCourseCredits > 24)
            {
                return (false, $"⚠️ Vượt quá số tín chỉ cho phép!\n" +
                                $"📊 Đã đăng ký: {registeredCredits} TC\n" +
                                $"📊 Môn này: {newCourseCredits} TC\n" +
                                $"📊 Tối đa: 24 TC/học kỳ");
            }

            return (true, "✅ Có thể đăng ký môn học này!");
        }
    }
}
