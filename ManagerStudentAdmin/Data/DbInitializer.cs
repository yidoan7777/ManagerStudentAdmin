using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Data
{
    /// <summary>
    /// Class để khởi tạo dữ liệu mặc định (Roles và Admin)
    /// </summary>
    public static class DbInitializer
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
          var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

      // Tạo các Roles nếu chưa tồn tại
string[] roleNames = { "Admin", "Teacher", "Student" };
        
    foreach (var roleName in roleNames)
            {
      var roleExist = await roleManager.RoleExistsAsync(roleName);
     if (!roleExist)
          {
         await roleManager.CreateAsync(new IdentityRole(roleName));
 }
            }

    // Tạo tài khoản Admin mặc định
     var adminEmail = "admin@studentmanager.com";
         var adminUser = await userManager.FindByEmailAsync(adminEmail);

       if (adminUser == null)
  {
                var newAdmin = new ApplicationUser
  {
        UserName = adminEmail,
           Email = adminEmail,
   EmailConfirmed = true,
          FullName = "Administrator",
      PhoneNumber = "0123456789",
  IsActive = true,
     IsApproved = true,
          CreatedDate = DateTime.Now
       };

                var createAdminResult = await userManager.CreateAsync(newAdmin, "Admin@123");
      
   if (createAdminResult.Succeeded)
     {
     await userManager.AddToRoleAsync(newAdmin, "Admin");
 }
            }
else
            {
     // Đảm bảo admin hiện tại được approved
if (!adminUser.IsApproved)
        {
      adminUser.IsApproved = true;
   await userManager.UpdateAsync(adminUser);
                }
            }

      // ĐÃ XÓA TẤT CẢ DỮ LIỆU MẪU
  // - Departments
// - Majors
            // - Classes
       // - Teachers
            // - Students
            // - Semesters
 // - Courses
     // - CourseClasses
      // - Grades
            
         // Chỉ giữ lại Roles và Admin
        }
    }
}
