using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize]
public class ProfileController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public ProfileController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var result = await _api.GetProfileAsync();
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Index(ProfileViewModel model)
    {
        var current = await _api.GetProfileAsync();
        if (!current.Succeeded || current.Data is null)
        {
            return await HandleFailureAsync(current, () => RedirectToAction("Index", "Dashboard"));
        }

        model.FormattedId = current.Data.FormattedId;
        model.Role = current.Data.Role;
        model.CreatedAt = current.Data.CreatedAt;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _api.UpdateProfileAsync(model);
        if (result.IsUnauthorized)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        if (!result.Succeeded || result.Data is null)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Unable to update profile.");
            return View(model);
        }

        await CookieSessionHelper.SignInUserCookieAsync(HttpContext, result.Data, isPersistent: false);
        TempData["SuccessMessage"] = "Your profile information has been updated.";
        return RedirectToAction(nameof(Index));
    }
}

