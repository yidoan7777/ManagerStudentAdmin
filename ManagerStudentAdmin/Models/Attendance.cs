using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model ?i?m danh
    /// </summary>
    public class Attendance
    {
   [Key]
        public int AttendanceId { get; set; }

    // Foreign keys
  [Required]
 public int StudentId { get; set; }

  [Required]
        public int CourseClassId { get; set; }

   [Required]
        public DateTime AttendanceDate { get; set; }

  [Required]
        [StringLength(20)]
   public string Status { get; set; } = "Có m?t"; // Có m?t, V?ng có phép, V?ng không phép, ?i mu?n

        [StringLength(500)]
        public string? Notes { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        // Navigation properties
        [ForeignKey("StudentId")]
    public Student? Student { get; set; }

        [ForeignKey("CourseClassId")]
  public CourseClass? CourseClass { get; set; }
    }
}
