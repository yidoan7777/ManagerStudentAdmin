using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
 /// <summary>
    /// Model Câu hỏi trong bài kiểm tra
    /// </summary>
    public class TestQuestion
    {
        [Key]
        public int QuestionId { get; set; }

    [Required]
  public int TestId { get; set; }

        [Required(ErrorMessage = "Nội dung câu hỏi là bắt buộc")]
        public string QuestionText { get; set; } = string.Empty;

      [Required]
     [StringLength(20)]
    public string QuestionType { get; set; } = "MultipleChoice"; // MultipleChoice, TrueFalse, Essay

        public string? OptionA { get; set; }
        public string? OptionB { get; set; }
        public string? OptionC { get; set; }
        public string? OptionD { get; set; }

  [StringLength(5)]
        public string? CorrectAnswer { get; set; } // A, B, C, D hoặc True/False

 public int Points { get; set; } = 1;

        public int OrderNumber { get; set; } // Thứ tự câu hỏi

      // Navigation properties
        [ForeignKey("TestId")]
        public OnlineTest? Test { get; set; }

        public ICollection<StudentAnswer> StudentAnswers { get; set; } = new List<StudentAnswer>();
    }
}
