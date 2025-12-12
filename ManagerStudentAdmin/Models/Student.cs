using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model Sinh viên
    /// </summary>
    public class Student
    {
    [Key]
        public int StudentId { get; set; }

        [Required(ErrorMessage = "Mã sinh viên là bắt buộc")]
        [StringLength(20)]
        public string StudentCode { get; set; } = string.Empty;

     // Foreign key tới ApplicationUser
  [Required]
        public string UserId { get; set; } = string.Empty;

        // Foreign key tới Lớp`
        public int? ClassId { get; set; }

   public DateTime? DateOfBirth { get; set; }

        [StringLength(10)]
        public string? Gender { get; set; } // Nam, Nữ, Khác

        [StringLength(200)]
    public string? PlaceOfBirth { get; set; }

        public DateTime EnrollmentDate { get; set; } = DateTime.Now;

        [StringLength(20)]
        public string? Status { get; set; } = "Active"; // Đang học, Tốt nghiệp, Bảo lưu, Thôi học

        [Column(TypeName = "decimal(3,2)")]
        public decimal? GPA { get; set; } // Điểm trung bình tích lũy

        // Navigation properties
[ForeignKey("UserId")]
 public ApplicationUser? User { get; set; }

 [ForeignKey("ClassId")]
      public Class? Class { get; set; }

        public ICollection<Grade> Grades { get; set; } = new List<Grade>();
        public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
    }
}
