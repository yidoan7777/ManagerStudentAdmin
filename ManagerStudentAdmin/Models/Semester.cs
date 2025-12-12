using System.ComponentModel.DataAnnotations;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model H?c k?
    /// </summary>
    public class Semester
    {
 [Key]
    public int SemesterId { get; set; }

 [Required(ErrorMessage = "Tên h?c k? là b?t bu?c")]
    [StringLength(100)]
     public string SemesterName { get; set; } = string.Empty; // Vd: H?c k? 1 - 2024-2025

 [StringLength(20)]
  public string? SemesterCode { get; set; } // Vd: HK1-2024

        public int Year { get; set; } // N?m h?c (Vd: 2024)

    public int Term { get; set; } = 1; // K? (1, 2, 3 - hè)

      public DateTime StartDate { get; set; }

        public DateTime EndDate { get; set; }

        public bool IsActive { get; set; } = true;

   // Navigation properties
        public ICollection<CourseClass> CourseClasses { get; set; } = new List<CourseClass>();
    }
}
