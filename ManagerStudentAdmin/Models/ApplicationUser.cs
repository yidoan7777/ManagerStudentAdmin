using Microsoft.AspNetCore.Identity;

namespace ManagerStudentAdmin.Models
{
    /// <summary>
    /// Model cho t?t c? ng??i dùng trong h? th?ng (Admin, Teacher, Student)
    /// K? th?a t? IdentityUser ?? s? d?ng ASP.NET Core Identity
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;
        public DateTime? DateOfBirth { get; set; }
        public string? Province { get; set; }
        public string? Address { get; set; }
        public string? Avatar { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;
        public bool IsApproved { get; set; } = false; // Ch? admin duy?t

        // Navigation properties
        public Student? Student { get; set; }
        public Teacher? Teacher { get; set; }
    }
}
