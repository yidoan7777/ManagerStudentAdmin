using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model L?p m�n h?c - Ph�n c�ng gi?ng vi�n d?y m�n h?c cho l?p trong h?c k? c? th?
    /// </summary>
    public class CourseClass
    {
        [Key]
   public int CourseClassId { get; set; }

  // Foreign keys
   [Required]
        public int CourseId { get; set; }

   [Required]
     public int ClassId { get; set; }

 [Required]
   public int SemesterId { get; set; }

        public int? TeacherId { get; set; }

  [StringLength(50)]
        public string? Schedule { get; set; } // Th? 2, 4, 6 (7h-9h)

  [StringLength(20)]
        public string? Room { get; set; } // Ph�ng h?c

        public DateTime? StartDate { get; set; }

  public DateTime? EndDate { get; set; }

        public bool IsActive { get; set; } = true;

     // Navigation properties
        [ForeignKey("CourseId")]
        public Course? Course { get; set; }

     [ForeignKey("ClassId")]
        public Class? Class { get; set; }

        [ForeignKey("SemesterId")]
 public Semester? Semester { get; set; }

        [ForeignKey("TeacherId")]
  public Teacher? Teacher { get; set; }

        public ICollection<Grade> Grades { get; set; } = new List<Grade>();
   public ICollection<Attendance> Attendances { get; set; } = new List<Attendance>();
   public ICollection<CourseMaterial> CourseMaterials { get; set; } = new List<CourseMaterial>();
   public ICollection<OnlineTest> OnlineTests { get; set; } = new List<OnlineTest>();
   public ICollection<CourseRegistration> CourseRegistrations { get; set; } = new List<CourseRegistration>();
    }
}
