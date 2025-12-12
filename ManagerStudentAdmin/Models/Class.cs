using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model L?p h?c (Vd: D19_CNTT1, D20_KT2)
    /// </summary>
    public class Class
    {
        [Key]
     public int ClassId { get; set; }

        [Required(ErrorMessage = "Tên l?p là b?t bu?c")]
  [StringLength(50)]
        public string ClassName { get; set; } = string.Empty;

        [StringLength(20)]
        public string? ClassCode { get; set; }

        // Bỏ MajorId và DepartmentId - không cần nữa
  public int? TeacherId { get; set; } // Giáo viên ch? nhi?m (optional)

        public int? CourseYear { get; set; } // N?m khóa (Vd: 2019, 2020)

   public bool IsActive { get; set; } = true;

        // Navigation properties
  [ForeignKey("TeacherId")]
   public Teacher? ClassTeacher { get; set; }

        public ICollection<Student> Students { get; set; } = new List<Student>();
     public ICollection<CourseClass> CourseClasses { get; set; } = new List<CourseClass>();
    }
}
