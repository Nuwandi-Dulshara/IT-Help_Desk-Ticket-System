using System.Security.Claims;
using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize]
public class SettingsController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public SettingsController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public IActionResult Index()
    {
        PopulateUserMetadata();
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        PopulateUserMetadata();
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var result = await _api.ChangePasswordAsync(model.CurrentPassword, model.NewPassword);
        if (result.IsUnauthorized)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        if (!result.Succeeded || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Unable to change password.");
            return View("Index", model);
        }

        await CookieSessionHelper.SignInUserCookieAsync(HttpContext, result.Data, isPersistent: false);
        TempData["SuccessMessage"] = "Your password has been changed successfully.";
        return RedirectToAction(nameof(Index));
    }

    private void PopulateUserMetadata()
    {
        ViewData["UserEmail"] = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name ?? "";
        ViewData["UserFullName"] = User.FindFirstValue("FullName") ?? User.Identity?.Name ?? "";
        ViewData["UserDepartment"] = User.FindFirstValue("Department") ?? "";
    }
}

