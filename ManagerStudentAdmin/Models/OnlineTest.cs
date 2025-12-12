using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model Bài kiểm tra/Bài tập trực tuyến
    /// </summary>
    public class OnlineTest
    {
        [Key]
        public int TestId { get; set; }

  [Required]
        public int CourseClassId { get; set; }

 [Required(ErrorMessage = "Tiêu đề là bắt buộc")]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required]
    public DateTime StartTime { get; set; }

  [Required]
        public DateTime EndTime { get; set; }

        public int DurationMinutes { get; set; } // Thời gian làm bài (phút)

        public int TotalPoints { get; set; } = 100;

        [StringLength(20)]
        public string TestType { get; set; } = "Quiz"; // Quiz, Assignment, Exam

        [StringLength(20)]
        public string? ExamType { get; set; } // null, "Midterm", "Final" - chỉ dùng khi TestType = "Exam"

        public bool IsPublished { get; set; } = false;

        public bool AllowLateSubmission { get; set; } = false;

    public DateTime CreatedDate { get; set; } = DateTime.Now;

 [Required]
  public string CreatedBy { get; set; } = string.Empty; // UserId of Teacher

        // Navigation properties
        [ForeignKey("CourseClassId")]
    public CourseClass? CourseClass { get; set; }

        [ForeignKey("CreatedBy")]
   public ApplicationUser? Creator { get; set; }

      public ICollection<TestQuestion> Questions { get; set; } = new List<TestQuestion>();
        public ICollection<StudentTestSubmission> Submissions { get; set; } = new List<StudentTestSubmission>();
    }
}
