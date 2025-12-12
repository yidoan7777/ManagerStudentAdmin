namespace ManagerStudentAdmin.Services
{
    /// <summary>
    /// Interface cho Validation Service - Kiểm tra điều kiện trước khi tạo/sửa
    /// TRÌNH TỰ: Ngành → Lớp → Môn học → Học kỳ → Lớp môn học → Đăng ký
    /// </summary>
    public interface IValidationService
    {
        /// <summary>
        /// Kiểm tra có thể tạo Lớp không (phải có Ngành trước)
        /// </summary>
        Task<(bool isValid, string message)> CanCreateClass();

        /// <summary>
        /// Kiểm tra có thể tạo Môn học không (phải có Ngành trước)
        /// </summary>
        Task<(bool isValid, string message)> CanCreateCourse();

        /// <summary>
        /// Kiểm tra có thể tạo Lớp môn học không (phải có Lớp + Môn + Học kỳ)
        /// </summary>
        Task<(bool isValid, string message)> CanCreateCourseClass();

        /// <summary>
        /// Kiểm tra sinh viên có thể đăng ký môn không (phải có Ngành + Lớp)
        /// </summary>
        Task<(bool isValid, string message)> CanStudentRegisterCourse(int studentId, int courseClassId);

        /// <summary>
        /// Kiểm tra học sinh có Ngành và Lớp chưa (trước khi đăng ký)
        /// </summary>
        Task<(bool isValid, string message)> ValidateStudentForRegistration(int studentId);
    }
}
