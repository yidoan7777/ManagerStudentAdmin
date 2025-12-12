using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model ?i?m s?
    /// </summary>
    public class Grade
    {
  [Key]
      public int GradeId { get; set; }

    // Foreign keys
  [Required]
        public int StudentId { get; set; }

        [Required]
        public int CourseClassId { get; set; }

     [Range(0, 10)]
    public decimal? AttendanceScore { get; set; } // ?i?m chuyên c?n

  [Range(0, 10)]
      public decimal? MidtermScore { get; set; } // ?i?m gi?a k?

     [Range(0, 10)]
   public decimal? FinalScore { get; set; } // ?i?m cu?i k?

        [Range(0, 10)]
   public decimal? AverageScore { get; set; } // ?i?m trung bình

   [StringLength(5)]
  public string? LetterGrade { get; set; } // A, B+, B, C+, C, D, F

 public DateTime? UpdatedDate { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        // Navigation properties
[ForeignKey("StudentId")]
        public Student? Student { get; set; }

  [ForeignKey("CourseClassId")]
        public CourseClass? CourseClass { get; set; }
    }
}
