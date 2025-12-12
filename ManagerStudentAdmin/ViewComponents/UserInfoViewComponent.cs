using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ManagerStudentAdmin.Models;

namespace ManagerStudentAdmin.ViewComponents
{
    public class UserInfoViewComponent : ViewComponent
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserInfoViewComponent(UserManager<ApplicationUser> userManager)
    {
 _userManager = userManager;
    }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);
            return View(user);
        }
    }
}
