using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Database Context cho toàn b? h? th?ng
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
   public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
   : base(options)
        {
        }

        // DbSet cho các b?ng
        public DbSet<Student> Students { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Class> Classes { get; set; }
        public DbSet<Course> Courses { get; set; }
   public DbSet<Semester> Semesters { get; set; }
      public DbSet<CourseClass> CourseClasses { get; set; }
        public DbSet<Grade> Grades { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        
   // DbSet mới cho tính năng e-learning
   public DbSet<CourseMaterial> CourseMaterials { get; set; }
    public DbSet<OnlineTest> OnlineTests { get; set; }
        public DbSet<TestQuestion> TestQuestions { get; set; }
   public DbSet<StudentTestSubmission> StudentTestSubmissions { get; set; }
   public DbSet<StudentAnswer> StudentAnswers { get; set; }
   public DbSet<Notification> Notifications { get; set; }
      
        // DbSet cho đăng ký môn học
        public DbSet<CourseRegistration> CourseRegistrations { get; set; }

     protected override void OnModelCreating(ModelBuilder builder)
        {
    base.OnModelCreating(builder);

     // C?u hình các m?i quan h? và ràng bu?c
      
        // Student - ApplicationUser (1-1)
        builder.Entity<Student>()
                .HasOne(s => s.User)
        .WithOne(u => u.Student)
.HasForeignKey<Student>(s => s.UserId)
           .OnDelete(DeleteBehavior.Cascade);

       // Teacher - ApplicationUser (1-1)
       builder.Entity<Teacher>()
    .HasOne(t => t.User)
  .WithOne(u => u.Teacher)
    .HasForeignKey<Teacher>(t => t.UserId)
     .OnDelete(DeleteBehavior.Cascade);
         
      // Class - Teacher (Ch? nhi?m)
    builder.Entity<Class>()
     .HasOne(c => c.ClassTeacher)
       .WithMany(t => t.Classes)
    .HasForeignKey(c => c.TeacherId)
     .OnDelete(DeleteBehavior.SetNull);

            // Student - Class
        builder.Entity<Student>()
         .HasOne(s => s.Class)
          .WithMany(c => c.Students)
 .HasForeignKey(s => s.ClassId)
       .OnDelete(DeleteBehavior.SetNull);

            // === CẤU HÌNH MỐI QUAN HỆ COURSE - CLASS - SEMESTER ===
            // Cascade Delete: Course/Class/Semester -> CourseClass -> Grade/Attendance/Materials/Tests
            
            // CourseClass - Course (Many-to-One)
            // Xóa Course -> Tự động xóa tất cả CourseClass liên quan
            builder.Entity<CourseClass>()
                .HasOne(cc => cc.Course)
                .WithMany(c => c.CourseClasses)
                .HasForeignKey(cc => cc.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // CourseClass - Class (Many-to-One)
            // Xóa Class -> Tự động xóa tất cả CourseClass liên quan
            builder.Entity<CourseClass>()
                .HasOne(cc => cc.Class)
                .WithMany(c => c.CourseClasses)
                .HasForeignKey(cc => cc.ClassId)
                .OnDelete(DeleteBehavior.Cascade);

            // CourseClass - Semester (Many-to-One)
            // Xóa Semester -> Tự động xóa tất cả CourseClass liên quan
            builder.Entity<CourseClass>()
                .HasOne(cc => cc.Semester)
                .WithMany(s => s.CourseClasses)
                .HasForeignKey(cc => cc.SemesterId)
                .OnDelete(DeleteBehavior.Cascade);

            // CourseClass - Teacher (Many-to-One)
            // Xóa Teacher -> SetNull (không xóa CourseClass, chỉ set TeacherId = null)
            builder.Entity<CourseClass>()
                .HasOne(cc => cc.Teacher)
                .WithMany(t => t.CourseClasses)
                .HasForeignKey(cc => cc.TeacherId)
                .OnDelete(DeleteBehavior.SetNull);

            // Grade - CourseClass
            // Xóa CourseClass -> Tự động xóa tất cả Grade liên quan
            builder.Entity<Grade>()
                .HasOne(g => g.CourseClass)
                .WithMany(cc => cc.Grades)
                .HasForeignKey(g => g.CourseClassId)
                .OnDelete(DeleteBehavior.Cascade);

            // Grade - Student
            // Xóa Student -> Tự động xóa tất cả Grade của sinh viên đó
            builder.Entity<Grade>()
                .HasOne(g => g.Student)
                .WithMany(s => s.Grades)
                .HasForeignKey(g => g.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            // Attendance - CourseClass
            // Xóa CourseClass -> Tự động xóa tất cả Attendance liên quan
            builder.Entity<Attendance>()
                .HasOne(a => a.CourseClass)
                .WithMany(cc => cc.Attendances)
                .HasForeignKey(a => a.CourseClassId)
                .OnDelete(DeleteBehavior.Cascade);

            // Attendance - Student
            // Xóa Student -> Tự động xóa tất cả Attendance của sinh viên đó
            builder.Entity<Attendance>()
                .HasOne(a => a.Student)
                .WithMany(s => s.Attendances)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

       // === CẤU HÌNH MỚI CHO E-LEARNING ===
            
   // CourseMaterial - CourseClass
   builder.Entity<CourseMaterial>()
.HasOne(cm => cm.CourseClass)
            .WithMany(cc => cc.CourseMaterials)
      .HasForeignKey(cm => cm.CourseClassId)
    .OnDelete(DeleteBehavior.Cascade);

    // CourseMaterial - ApplicationUser (Uploader)
            builder.Entity<CourseMaterial>()
         .HasOne(cm => cm.Uploader)
      .WithMany()
    .HasForeignKey(cm => cm.UploadedBy)
  .OnDelete(DeleteBehavior.Restrict);

            // OnlineTest - CourseClass
            builder.Entity<OnlineTest>()
        .HasOne(ot => ot.CourseClass)
 .WithMany(cc => cc.OnlineTests)
         .HasForeignKey(ot => ot.CourseClassId)
                .OnDelete(DeleteBehavior.Cascade);

  // OnlineTest - ApplicationUser (Creator)
          builder.Entity<OnlineTest>()
.HasOne(ot => ot.Creator)
        .WithMany()
     .HasForeignKey(ot => ot.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // TestQuestion - OnlineTest
 builder.Entity<TestQuestion>()
.HasOne(tq => tq.Test)
                .WithMany(ot => ot.Questions)
          .HasForeignKey(tq => tq.TestId)
    .OnDelete(DeleteBehavior.Cascade);

            // StudentTestSubmission - OnlineTest
            builder.Entity<StudentTestSubmission>()
      .HasOne(sts => sts.Test)
        .WithMany(ot => ot.Submissions)
            .HasForeignKey(sts => sts.TestId)
                .OnDelete(DeleteBehavior.Cascade);

            // StudentTestSubmission - Student
            // Xóa Student -> Tự động xóa tất cả bài thi của sinh viên đó
            builder.Entity<StudentTestSubmission>()
                .HasOne(sts => sts.Student)
                .WithMany()
                .HasForeignKey(sts => sts.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            // StudentAnswer - StudentTestSubmission
         builder.Entity<StudentAnswer>()
        .HasOne(sa => sa.Submission)
                .WithMany(sts => sts.Answers)
       .HasForeignKey(sa => sa.SubmissionId)
          .OnDelete(DeleteBehavior.Cascade);

            // StudentAnswer - TestQuestion
    builder.Entity<StudentAnswer>()
             .HasOne(sa => sa.Question)
   .WithMany(tq => tq.StudentAnswers)
                .HasForeignKey(sa => sa.QuestionId)
  .OnDelete(DeleteBehavior.Restrict);

         // Cấu hình precision cho decimal
       builder.Entity<Grade>()
                .Property(g => g.AttendanceScore)
    .HasPrecision(4, 2);

     builder.Entity<Grade>()
 .Property(g => g.MidtermScore)
   .HasPrecision(4, 2);

            builder.Entity<Grade>()
           .Property(g => g.FinalScore)
                .HasPrecision(4, 2);

            builder.Entity<Grade>()
     .Property(g => g.AverageScore)
                .HasPrecision(4, 2);

 // Tạo unique index
  builder.Entity<Student>()
      .HasIndex(s => s.StudentCode)
              .IsUnique();

       builder.Entity<Teacher>()
       .HasIndex(t => t.TeacherCode)
     .IsUnique();

     builder.Entity<Course>()
   .HasIndex(c => c.CourseCode)
  .IsUnique();

            // === UNIQUE INDEX CHO COURSECLASS ===
            // Đảm bảo 1 môn học chỉ được dạy 1 lần cho 1 lớp trong 1 học kỳ bởi 1 giảng viên
            builder.Entity<CourseClass>()
                .HasIndex(cc => new { cc.CourseId, cc.ClassId, cc.SemesterId })
                .IsUnique();

            // === UNIQUE INDEX CHO GRADE ===
            // Đảm bảo 1 sinh viên chỉ có 1 điểm cho 1 môn học (CourseClass)
            builder.Entity<Grade>()
                .HasIndex(g => new { g.StudentId, g.CourseClassId })
                .IsUnique();

            // === CẤU HÌNH CHO ĐĂNG Ký MÔN HỌC ===
          
            // CourseRegistration - Student
            // Xóa Student -> NO ACTION (tránh multiple cascade paths với CourseClass)
            builder.Entity<CourseRegistration>()
                .HasOne(cr => cr.Student)
                .WithMany()
                .HasForeignKey(cr => cr.StudentId)
                .OnDelete(DeleteBehavior.NoAction);

            // CourseRegistration - CourseClass
            // Xóa CourseClass -> Tự động xóa tất cả CourseRegistration liên quan
            builder.Entity<CourseRegistration>()
                .HasOne(cr => cr.CourseClass)
                .WithMany(cc => cc.CourseRegistrations)
                .HasForeignKey(cr => cr.CourseClassId)
                .OnDelete(DeleteBehavior.Cascade);

          // CourseRegistration - Approver
            builder.Entity<CourseRegistration>()
           .HasOne(cr => cr.Approver)
      .WithMany()
      .HasForeignKey(cr => cr.ApprovedBy)
                .OnDelete(DeleteBehavior.SetNull);

            // Tạo unique index cho CourseRegistration (1 sinh viên chỉ đăng ký 1 lần cho 1 môn)
     builder.Entity<CourseRegistration>()
         .HasIndex(cr => new { cr.StudentId, cr.CourseClassId })
   .IsUnique();
        }
    }
}
