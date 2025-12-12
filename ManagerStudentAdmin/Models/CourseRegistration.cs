using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model Đăng ký môn học - Sinh viên đăng ký các môn học
    /// </summary>
    public class CourseRegistration
    {
 [Key]
public int RegistrationId { get; set; }

        // Foreign keys
        [Required]
        public int StudentId { get; set; }

   [Required]
public int CourseClassId { get; set; }

        [Required]
  public DateTime RegistrationDate { get; set; } = DateTime.Now;

        [StringLength(20)]
        public string Status { get; set; } = "Đang chờ"; // Đang chờ, Đã duyệt, Từ chối, Đã hủy

  [StringLength(500)]
        public string? Notes { get; set; }

        public DateTime? ApprovedDate { get; set; }

        public string? ApprovedBy { get; set; } // UserId của người duyệt

        // Navigation properties
        [ForeignKey("StudentId")]
        public Student? Student { get; set; }

  [ForeignKey("CourseClassId")]
   public CourseClass? CourseClass { get; set; }

        [ForeignKey("ApprovedBy")]
      public ApplicationUser? Approver { get; set; }
    }
}
