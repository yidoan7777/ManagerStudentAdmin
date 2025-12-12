using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.Services;
using Microsoft.EntityFrameworkCore;

namespace ManagerStudentAdmin.Tests.Services;

public class ValidationServiceTests
{
    private static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    private static ApplicationUser CreateUser(string id, string fullName)
        => new()
        {
            Id = id,
            UserName = $"{fullName.Replace(" ", "").ToLower()}@example.com",
            Email = $"{fullName.Replace(" ", "").ToLower()}@example.com",
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = true,
            IsApproved = true
        };

    [Fact]
    public async Task CanCreateCourseClass_ReturnsFalse_WhenNoActiveClass()
    {
        using var context = CreateContext();
        context.Courses.Add(new Course { CourseId = 1, CourseName = "Calculus", Credits = 3 });
        context.Semesters.Add(new Semester
        {
            SemesterId = 1,
            SemesterName = "Fall 2025",
            Year = 2025,
            Term = 1,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddMonths(4),
            IsActive = true
        });
        await context.SaveChangesAsync();

        var service = new ValidationService(context);

        var (isValid, message) = await service.CanCreateCourseClass();

        Assert.False(isValid);
        Assert.Contains("Chưa có Lớp học", message);
    }

    [Fact]
    public async Task CanCreateCourseClass_ReturnsTrue_WhenAllDependenciesExist()
    {
        using var context = CreateContext();
        context.Courses.Add(new Course { CourseId = 1, CourseName = "Calculus", Credits = 3 });
        context.Semesters.Add(new Semester
        {
            SemesterId = 1,
            SemesterName = "Fall 2025",
            Year = 2025,
            Term = 1,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddMonths(4),
            IsActive = true
        });
        context.Classes.Add(new Class { ClassId = 1, ClassName = "CNTT-1", IsActive = true });
        await context.SaveChangesAsync();

        var service = new ValidationService(context);

        var (isValid, _) = await service.CanCreateCourseClass();

        Assert.True(isValid);
    }

    [Fact]
    public async Task ValidateStudentForRegistration_ReturnsFalse_WhenStudentMissingClass()
    {
        using var context = CreateContext();
        var user = CreateUser("stu-1", "Student One");
        context.Users.Add(user);
        context.Students.Add(new Student
        {
            StudentId = 1,
            StudentCode = "SV001",
            UserId = user.Id
        });
        await context.SaveChangesAsync();

        var service = new ValidationService(context);

        var (isValid, message) = await service.ValidateStudentForRegistration(1);

        Assert.False(isValid);
        Assert.Contains("chưa được phân Lớp", message);
    }

    [Fact]
    public async Task CanStudentRegisterCourse_ReturnsFalse_WhenAlreadyRegistered()
    {
        using var context = CreateContext();
        var (student, courseClass) = await SeedStudentAndCourseClassAsync(context);
        context.CourseRegistrations.Add(new CourseRegistration
        {
            RegistrationId = 1,
            StudentId = student.StudentId,
            CourseClassId = courseClass.CourseClassId,
            Status = "Đang chờ"
        });
        await context.SaveChangesAsync();

        var service = new ValidationService(context);

        var (isValid, message) = await service.CanStudentRegisterCourse(student.StudentId, courseClass.CourseClassId);

        Assert.False(isValid);
        Assert.Contains("đăng ký môn học này rồi", message);
    }

    [Fact]
    public async Task CanStudentRegisterCourse_ReturnsFalse_WhenCreditLimitExceeded()
    {
        using var context = CreateContext();
        var (student, targetCourseClass) = await SeedStudentAndCourseClassAsync(context, credits: 4);

        // Seed two approved registrations totaling 22 credits in the same semester
        var extraCourse1 = await SeedCourseClassAsync(context, courseId: 200, credits: 12, semesterId: targetCourseClass.SemesterId);
        var extraCourse2 = await SeedCourseClassAsync(context, courseId: 300, credits: 10, semesterId: targetCourseClass.SemesterId);

        context.CourseRegistrations.AddRange(
            new CourseRegistration
            {
                RegistrationId = 10,
                StudentId = student.StudentId,
                CourseClassId = extraCourse1.CourseClassId,
                Status = "Đã duyệt"
            },
            new CourseRegistration
            {
                RegistrationId = 11,
                StudentId = student.StudentId,
                CourseClassId = extraCourse2.CourseClassId,
                Status = "Đã duyệt"
            });

        await context.SaveChangesAsync();

        var service = new ValidationService(context);

        var (isValid, message) = await service.CanStudentRegisterCourse(student.StudentId, targetCourseClass.CourseClassId);

        Assert.False(isValid);
        Assert.Contains("Vượt quá số tín chỉ", message);
    }

    [Fact]
    public async Task CanStudentRegisterCourse_ReturnsTrue_WhenAllConditionsMet()
    {
        using var context = CreateContext();
        var (student, courseClass) = await SeedStudentAndCourseClassAsync(context);

        var service = new ValidationService(context);

        var (isValid, message) = await service.CanStudentRegisterCourse(student.StudentId, courseClass.CourseClassId);

        Assert.True(isValid);
        Assert.Contains("Có thể đăng ký", message);
    }

    private static async Task<(Student student, CourseClass courseClass)> SeedStudentAndCourseClassAsync(ApplicationDbContext context, int credits = 3)
    {
        var studentUser = CreateUser("stu-1", "Student One");
        var teacherUser = CreateUser("teacher-1", "Teacher One");

        context.Users.AddRange(studentUser, teacherUser);

        var teacher = new Teacher
        {
            TeacherId = 1,
            TeacherCode = "TC001",
            UserId = teacherUser.Id
        };

        var @class = new Class
        {
            ClassId = 1,
            ClassName = "CNTT-1",
            IsActive = true
        };

        var student = new Student
        {
            StudentId = 1,
            StudentCode = "SV001",
            UserId = studentUser.Id,
            ClassId = @class.ClassId
        };

        var semester = new Semester
        {
            SemesterId = 1,
            SemesterName = "Fall 2025",
            SemesterCode = "F25",
            Year = 2025,
            Term = 1,
            StartDate = DateTime.Today,
            EndDate = DateTime.Today.AddMonths(4),
            IsActive = true
        };

        var course = new Course
        {
            CourseId = 1,
            CourseName = "Calculus",
            Credits = credits
        };

        var courseClass = new CourseClass
        {
            CourseClassId = 1,
            CourseId = course.CourseId,
            ClassId = @class.ClassId,
            SemesterId = semester.SemesterId,
            TeacherId = teacher.TeacherId,
            Course = course,
            Class = @class,
            Semester = semester,
            Teacher = teacher,
            IsActive = true
        };

        context.Teachers.Add(teacher);
        context.Classes.Add(@class);
        context.Students.Add(student);
        context.Semesters.Add(semester);
        context.Courses.Add(course);
        context.CourseClasses.Add(courseClass);

        await context.SaveChangesAsync();

        return (student, courseClass);
    }

    private static async Task<CourseClass> SeedCourseClassAsync(ApplicationDbContext context, int courseId, int credits, int semesterId)
    {
        var course = new Course
        {
            CourseId = courseId,
            CourseName = $"Course {courseId}",
            Credits = credits
        };

        var @class = new Class
        {
            ClassId = courseId,
            ClassName = $"Class {courseId}",
            IsActive = true
        };

        var teacherUser = CreateUser($"teacher-{courseId}", $"Teacher {courseId}");
        context.Users.Add(teacherUser);

        var teacher = new Teacher
        {
            TeacherId = courseId,
            TeacherCode = $"TC{courseId}",
            UserId = teacherUser.Id,
            User = teacherUser
        };

        var semester = await context.Semesters.FindAsync(semesterId)
                       ?? throw new InvalidOperationException("Semester must exist before seeding course class.");

        var courseClass = new CourseClass
        {
            CourseClassId = courseId,
            CourseId = course.CourseId,
            ClassId = @class.ClassId,
            SemesterId = semester.SemesterId,
            TeacherId = teacher.TeacherId,
            Course = course,
            Class = @class,
            Teacher = teacher,
            Semester = semester,
            IsActive = true
        };

        context.Courses.Add(course);
        context.Classes.Add(@class);
        context.Teachers.Add(teacher);
        context.CourseClasses.Add(courseClass);

        await context.SaveChangesAsync();

        return courseClass;
    }
}

