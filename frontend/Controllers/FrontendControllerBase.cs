using ITHelpDesk.Frontend.ApiServices;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

public abstract class FrontendControllerBase : Controller
{
    protected async Task<IActionResult> HandleFailureAsync<T>(ApiResult<T> result, Func<IActionResult> onNotFound)
    {
        if (result.IsUnauthorized)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToPage("/Account/Login", new
            {
                area = "Identity",
                deactivated = result.IsDeactivated ? (bool?)true : null
            });
        }

        if (result.IsForbidden)
        {
            return Forbid();
        }

        if (result.IsNotFound)
        {
            TempData["ErrorMessage"] = result.Message;
            return onNotFound();
        }

        TempData["ErrorMessage"] = result.Message;
        return onNotFound();
    }
}

