using System.ComponentModel.DataAnnotations;

namespace ManagerStudentAdmin.ViewModels
{
    public class RegisterViewModel
 {
        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

     [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        [StringLength(100, ErrorMessage = "Mật khẩu phải có ít nhất {2} ký tự", MinimumLength = 6)]
        [DataType(DataType.Password)]
     [Display(Name = "Mật khẩu")]
      public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
        [Display(Name = "Xác nhận mật khẩu")]
        [Compare("Password", ErrorMessage = "Mật khẩu xác nhận không khớp")]
  public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Họ tên là bắt buộc")]
        [Display(Name = "Họ và tên")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

     [Required(ErrorMessage = "Ngày sinh là bắt buộc")]
        [Display(Name = "Ngày sinh")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required(ErrorMessage = "Tỉnh/Thành phố là bắt buộc")]
 [Display(Name = "Tỉnh/Thành phố")]
        public string Province { get; set; } = string.Empty;

        [Display(Name = "Địa chỉ chi tiết")]
     [StringLength(200)]
        public string? Address { get; set; }

        [Required(ErrorMessage = "Loại tài khoản là bắt buộc")]
        [Display(Name = "Loại tài khoản")]
     public string AccountType { get; set; } = string.Empty; // "Student" hoặc "Teacher"

        [Display(Name = "Số điện thoại")]
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? PhoneNumber { get; set; }
    }
}
