using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model Môn học
    /// GHI CHÚ: Môn học không thuộc Lớp/Khoa cụ thể, 
    /// mà được gán vào Lớp thông qua CourseClass (Lớp môn học)
    /// </summary>
    public class Course
    {
   [Key]
    public int CourseId { get; set; }

      [Required(ErrorMessage = "Tên môn học là bắt buộc")]
     [StringLength(100)]
     public string CourseName { get; set; } = string.Empty;

        [StringLength(20)]
      public string? CourseCode { get; set; }

        [Range(1, 10)]
public int Credits { get; set; } = 3; // Số tín chỉ

        [StringLength(500)]
      public string? Description { get; set; }

     public bool IsActive { get; set; } = true;

        // BỎ DepartmentId - Môn học không trực tiếp thuộc Khoa
        // public int? DepartmentId { get; set; }

        // Navigation properties
        public ICollection<CourseClass> CourseClasses { get; set; } = new List<CourseClass>();
    }
}
