using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class CategoriesController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public CategoriesController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, DateTime? createdDate, int page = 1)
    {
        var result = await _api.GetCategoriesAsync(search, createdDate, page);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await _api.GetCategoryDetailsAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        return View(result.Data);
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _api.CreateCategoryAsync(model);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError("Name", result.Message ?? "Unable to create category.");
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _api.GetCategoryForEditAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _api.UpdateCategoryAsync(id, model);
        if (result.IsUnauthorized || result.IsForbidden || result.IsNotFound)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError("Name", result.Message ?? "Unable to update category.");
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _api.DeleteCategoryAsync(id);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}

