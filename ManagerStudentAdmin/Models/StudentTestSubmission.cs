using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
/// <summary>
    /// Model Bài làm của sinh viên
    /// </summary>
    public class StudentTestSubmission
 {
        [Key]
        public int SubmissionId { get; set; }

        [Required]
        public int TestId { get; set; }

        [Required]
        public int StudentId { get; set; }

     public DateTime SubmissionTime { get; set; } = DateTime.Now;

   public DateTime? StartTime { get; set; }

      public int? TotalScore { get; set; }

        public bool IsGraded { get; set; } = false;

        public bool IsLate { get; set; } = false;

        [StringLength(500)]
        public string? TeacherComment { get; set; }

        // Navigation properties
        [ForeignKey("TestId")]
    public OnlineTest? Test { get; set; }

        [ForeignKey("StudentId")]
   public Student? Student { get; set; }

     public ICollection<StudentAnswer> Answers { get; set; } = new List<StudentAnswer>();
    }
}
