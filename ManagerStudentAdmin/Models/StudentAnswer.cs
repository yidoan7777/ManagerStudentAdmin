using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
  /// <summary>
    /// Model Câu trả lời của sinh viên
    /// </summary>
    public class StudentAnswer
    {
      [Key]
public int AnswerId { get; set; }

        [Required]
   public int SubmissionId { get; set; }

        [Required]
public int QuestionId { get; set; }

        [StringLength(5)]
    public string? SelectedOption { get; set; } // A, B, C, D hoặc True/False

  public string? EssayAnswer { get; set; } // Dành cho câu tự luận

        public bool IsCorrect { get; set; } = false;

        public int PointsEarned { get; set; } = 0;

    // Navigation properties
      [ForeignKey("SubmissionId")]
  public StudentTestSubmission? Submission { get; set; }

        [ForeignKey("QuestionId")]
  public TestQuestion? Question { get; set; }
}
}
