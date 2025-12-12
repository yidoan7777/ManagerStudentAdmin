using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;
using ManagerStudentAdmin.ViewModels;
using ManagerStudentAdmin.Services;

namespace ManagerStudentAdmin.Controllers
{
    /// <summary>
    /// Controller xử lý đăng nhập, đăng xuất, đổi mật khẩu, đăng ký
    /// </summary>
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
     private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<AccountController> _logger;
    private readonly INotificationService _notificationService;
        private readonly ApplicationDbContext _context;

        public AccountController(
   UserManager<ApplicationUser> userManager,
         SignInManager<ApplicationUser> signInManager,
      ILogger<AccountController> logger,
      INotificationService notificationService,
        ApplicationDbContext context)
   {
      _userManager = userManager;
      _signInManager = signInManager;
         _logger = logger;
        _notificationService = notificationService;
 _context = context;
        }

        // GET: /Account/Login
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string? returnUrl = null, string? message = null)
        {
            // Nếu đã đăng nhập rồi, redirect về trang chủ tương ứng
 if (User.Identity?.IsAuthenticated == true)
         {
        var user = await _userManager.GetUserAsync(User);
          if (user != null)
                {
         var roles = await _userManager.GetRolesAsync(user);
   if (roles.Contains("Admin"))
        {
       return RedirectToAction("Index", "Admin");
  }
    else if (roles.Contains("Teacher"))
         {
          return RedirectToAction("Index", "Teacher");
          }
     else if (roles.Contains("Student"))
   {
    return RedirectToAction("Index", "Student");
 }
      }
      }

            // Hiển thị thông báo nếu có
            if (!string.IsNullOrEmpty(message))
            {
                TempData["ErrorMessage"] = message;
            }

            ViewData["ReturnUrl"] = returnUrl;
      return View();
 }

     // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
  [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
         ViewData["ReturnUrl"] = returnUrl;

       if (ModelState.IsValid)
       {
           var user = await _userManager.FindByEmailAsync(model.Email);
 
       // Kiểm tra tài khoản đã được duyệt chưa
        if (user != null && !user.IsApproved)
{
      ModelState.AddModelError(string.Empty, "Tài khoản của bạn đang chờ admin phê duyệt.");
         return View(model);
   }

       // Kiểm tra tài khoản có bị vô hiệu hóa không
        if (user != null && !user.IsActive)
{
      ModelState.AddModelError(string.Empty, "Your account has been deactivated. Please contact the administrator.");
         return View(model);
   }

                var result = await _signInManager.PasswordSignInAsync(
model.Email, 
     model.Password, 
      model.RememberMe, 
         lockoutOnFailure: true);

  if (result.Succeeded)
     {
        _logger.LogInformation("Người dùng đăng nhập thành công.");
  
            // Redirect dựa trên vai trò
         if (user != null)
            {
              var roles = await _userManager.GetRolesAsync(user);
             if (roles.Contains("Admin"))
   {
        return RedirectToAction("Index", "Admin");
             }
     else if (roles.Contains("Teacher"))
     {
           return RedirectToAction("Index", "Teacher");
          }
          else if (roles.Contains("Student"))
   {
              return RedirectToAction("Index", "Student");
          }
        }

          return RedirectToLocal(returnUrl);
}
       if (result.IsLockedOut)
         {
    _logger.LogWarning("Tài khoản bị khóa.");
         ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị khóa do đăng nhập sai quá nhiều lần.");
          return View(model);
     }
         else
      {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
         return View(model);
             }
 }

          return View(model);
        }

        // GET: /Account/Register
     [HttpGet]
        [AllowAnonymous]
  public IActionResult Register()
   {
            return View();
      }

   // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
     [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
if (ModelState.IsValid)
 {
        // Kiểm tra email đã tồn tại chưa
    var existingUser = await _userManager.FindByEmailAsync(model.Email);
   if (existingUser != null)
              {
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
         return View(model);
  }

       var user = new ApplicationUser
      {
         UserName = model.Email,
        Email = model.Email,
           FullName = model.FullName,
   DateOfBirth = model.DateOfBirth,
            Province = model.Province,
           Address = model.Address,
        PhoneNumber = model.PhoneNumber,
       IsActive = true,
       IsApproved = false, // Chờ admin duyệt
        CreatedDate = DateTime.Now
                };

        var result = await _userManager.CreateAsync(user, model.Password);

    if (result.Succeeded)
         {
   // Gán role cho user
  if (model.AccountType == "Student")
   {
      await _userManager.AddToRoleAsync(user, "Student");

        // TẠO STUDENT RECORD - QUAN TRỌNG!
        // Generate mã SV theo format BD0001 (4 chữ số)
        var lastStudent = await _context.Students
            .Where(s => s.StudentCode.StartsWith("BD"))
            .OrderByDescending(s => s.StudentCode)
            .FirstOrDefaultAsync();

        int nextNumber = 1;
        if (lastStudent != null)
        {
            var codeNumber = lastStudent.StudentCode.Substring(2);
            if (int.TryParse(codeNumber, out int lastNumber))
            {
                nextNumber = lastNumber + 1;
            }
        }
        var studentCode = $"BD{nextNumber:D4}";

  var student = new Student
      {
    UserId = user.Id,
    StudentCode = studentCode, // Auto generate BD00000 format
    DateOfBirth = model.DateOfBirth,
    Gender = "Khác",
           Status = "Pending Approval",
EnrollmentDate = DateTime.Now
   };
             _context.Students.Add(student);
        }
       else if (model.AccountType == "Teacher")
     {
  await _userManager.AddToRoleAsync(user, "Teacher");

               // TẠO TEACHER RECORD - QUAN TRỌNG!
       var teacher = new Teacher
            {
 UserId = user.Id,
     TeacherCode = $"GV{DateTime.Now:yyyyMMddHHmmss}", // Auto generate
         Status = "Pending Approval",
       HireDate = DateTime.Now
                   };
     _context.Teachers.Add(teacher);
  }

            // GỌI SaveChangesAsync() CHỈ 1 LẦN Ở CUỐI
            await _context.SaveChangesAsync();

     _logger.LogInformation("Người dùng đã tạo tài khoản mới với mật khẩu.");
  
            // Gửi thông báo cho admin
       await _notificationService.SendToRoleAsync(
  "Admin",
     "Tài khoản mới chờ duyệt",
     $"Người dùng {user.FullName} ({user.Email}) đã đăng ký tài khoản mới với vai trò {model.AccountType}. Vui lòng kiểm tra và phê duyệt.",
    "Info",
       "/Admin/PendingUsers",
         user.Id
  );

 TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đợi admin phê duyệt tài khoản của bạn.";
   return RedirectToAction("Login");
   }

     foreach (var error in result.Errors)
        {
             ModelState.AddModelError(string.Empty, error.Description);
  }
            }

       return View(model);
        }

        // POST: /Account/Logout
 [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
 {
      await _signInManager.SignOutAsync();
         
            // Xóa toàn bộ cookie authentication
            foreach (var cookie in Request.Cookies.Keys)
            {
  if (cookie.StartsWith(".AspNetCore"))
          {
      Response.Cookies.Delete(cookie);
    }
  }
     
            _logger.LogInformation("Người dùng đã đăng xuất.");
            TempData["SuccessMessage"] = "Đăng xuất thành công!";
      return RedirectToAction("Login", "Account");
     }

        // GET: /Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: /Account/ChangePassword
        [HttpGet]
        [Authorize]
   public IActionResult ChangePassword()
     {
 return View();
        }

 // POST: /Account/ChangePassword
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
      public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
   {
        if (!ModelState.IsValid)
            {
 return View(model);
          }

      var user = await _userManager.GetUserAsync(User);
            if (user == null)
 {
   return RedirectToAction("Login");
        }

          var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (result.Succeeded)
            {
  await _signInManager.RefreshSignInAsync(user);
              _logger.LogInformation("Đổi mật khẩu thành công.");
  TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
        return RedirectToAction("ChangePassword");
}

            foreach (var error in result.Errors)
            {
        ModelState.AddModelError(string.Empty, error.Description);
     }

            return View(model);
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
     return Redirect(returnUrl);
 }
   else
            {
          return RedirectToAction("Index", "Home");
      }
      }
    }
}
