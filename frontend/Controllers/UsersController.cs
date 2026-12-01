using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public UsersController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? roleFilter, string? statusFilter, int page = 1)
    {
        var result = await _api.GetUsersAsync(search, roleFilter, statusFilter, page);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Details(string id)
    {
        var result = await _api.GetUserDetailsAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var result = await _api.GetUserForEditAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string id, EditUserViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _api.UpdateUserAsync(id, model);
        if (result.IsUnauthorized || result.IsForbidden || result.IsNotFound)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Unable to update user.");
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ChangeRole(string id, string newRole)
    {
        var result = await _api.ChangeUserRoleAsync(id, newRole);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Activate(string id)
    {
        var result = await _api.ActivateUserAsync(id);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Deactivate(string id)
    {
        var result = await _api.DeactivateUserAsync(id);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}

