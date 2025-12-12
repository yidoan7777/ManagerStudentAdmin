using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.Filters
{
    /// <summary>
    /// Filter kiểm tra tài khoản có bị vô hiệu hóa không
    /// Nếu tài khoản bị vô hiệu hóa, sẽ đăng xuất và redirect về trang đăng nhập
    /// </summary>
    public class CheckActiveUserAttribute : ActionFilterAttribute
    {
        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Bỏ qua nếu action có [AllowAnonymous]
            var allowAnonymous = context.ActionDescriptor.EndpointMetadata
                .Any(em => em is AllowAnonymousAttribute);
            
            if (allowAnonymous)
            {
                await next();
                return;
            }

            // Chỉ kiểm tra nếu user đã đăng nhập
            if (context.HttpContext.User.Identity?.IsAuthenticated == true)
            {
                var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                var signInManager = context.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
                
                var user = await userManager.GetUserAsync(context.HttpContext.User);
                
                // Nếu tài khoản bị vô hiệu hóa, đăng xuất và redirect
                if (user != null && !user.IsActive)
                {
                    await signInManager.SignOutAsync();
                    
                    // Lưu thông báo vào TempData
                    var tempDataFactory = context.HttpContext.RequestServices.GetRequiredService<ITempDataDictionaryFactory>();
                    var tempData = tempDataFactory.GetTempData(context.HttpContext);
                    tempData["ErrorMessage"] = "Your account has been deactivated. Please contact the administrator.";
                    
                    context.Result = new RedirectToActionResult("Login", "Account", null);
                    return;
                }
            }
            
            await next();
        }
    }
}

