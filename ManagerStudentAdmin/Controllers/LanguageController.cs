using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace ManagerStudentAdmin.Controllers
{
    public class LanguageController : Controller
    {
        [HttpGet]
        public IActionResult SetLanguage(string culture, string returnUrl)
        {
            // Validate culture
            if (string.IsNullOrEmpty(culture) || (culture != "vi" && culture != "en"))
            {
                culture = "vi"; // Default to Vietnamese
            }

            // Create RequestCulture
            var requestCulture = new RequestCulture(culture);
            
            // Set cookie with proper options - using the standard method
            var cookieValue = CookieRequestCultureProvider.MakeCookieValue(requestCulture);
            
            var cookieOptions = new CookieOptions 
            { 
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                Path = "/",
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                HttpOnly = false, // Allow JavaScript access if needed
                Secure = Request.IsHttps // Set Secure flag only for HTTPS
            };
            
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                cookieValue,
                cookieOptions
            );

            // Ensure returnUrl is safe
            if (string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl))
            {
                returnUrl = "/";
            }

            // Add a timestamp to force browser refresh and ensure cookie is read
            var separator = returnUrl.Contains("?") ? "&" : "?";
            var refreshUrl = $"{returnUrl}{separator}_lang={culture}&_t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

            // Use Redirect to ensure cookie is sent with the response
            return Redirect(refreshUrl);
        }
    }
}

