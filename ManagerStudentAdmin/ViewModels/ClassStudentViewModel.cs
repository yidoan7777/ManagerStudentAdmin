using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.ViewModels
{
    /// <summary>
    /// View model giúp hiển thị sinh viên cùng trạng thái tương ứng trong lớp
    /// </summary>
    public class ClassStudentViewModel
    {
        public Student Student { get; set; } = null!;
        public string Status { get; set; } = string.Empty;
    }
}

