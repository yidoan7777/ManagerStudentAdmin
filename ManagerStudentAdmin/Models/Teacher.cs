using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model Gi?ng viên
    /// </summary>
    public class Teacher
    {
        [Key]
    public int TeacherId { get; set; }

        [Required(ErrorMessage = "Mã gi?ng viên là b?t bu?c")]
      [StringLength(20)]
     public string TeacherCode { get; set; } = string.Empty;

        // Foreign key t?i ApplicationUser
  [Required]
      public string UserId { get; set; } = string.Empty;

     [StringLength(100)]
        public string? Specialization { get; set; } // Chuyên môn

        [StringLength(50)]
        public string? Degree { get; set; } // H?c v? (Th?c s?, Ti?n s?)

        public DateTime? HireDate { get; set; } // Ngày vào làm

        [StringLength(20)]
        public string? Status { get; set; } = "?ang làm vi?c";

        // Navigation properties
        [ForeignKey("UserId")]
   public ApplicationUser? User { get; set; }

        public ICollection<Class> Classes { get; set; } = new List<Class>(); // L?p ch? nhi?m
 public ICollection<CourseClass> CourseClasses { get; set; } = new List<CourseClass>(); // Môn d?y
    }
}
