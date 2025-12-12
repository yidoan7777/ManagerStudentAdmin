using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model Tài liệu môn học (PDF, DOCX, PPT, etc.)
    /// </summary>
    public class CourseMaterial
    {
        [Key]
        public int MaterialId { get; set; }

   [Required]
        public int CourseClassId { get; set; }

        [Required(ErrorMessage = "Tên tài liệu là bắt buộc")]
    [StringLength(200)]
        public string MaterialName { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
   [StringLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [StringLength(50)]
        public string? FileType { get; set; } // PDF, DOCX, PPTX, etc.

        public long FileSize { get; set; } // Bytes

        public DateTime UploadDate { get; set; } = DateTime.Now;

   [Required]
        public string UploadedBy { get; set; } = string.Empty; // UserId of Teacher

     public int DownloadCount { get; set; } = 0;

 public bool IsActive { get; set; } = true;

        // Navigation properties
        [ForeignKey("CourseClassId")]
        public CourseClass? CourseClass { get; set; }

        [ForeignKey("UploadedBy")]
        public ApplicationUser? Uploader { get; set; }
    }
}
