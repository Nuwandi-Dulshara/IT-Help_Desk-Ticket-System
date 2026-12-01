using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class PrioritiesController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public PrioritiesController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? search,
        TicketPriority? priority,
        TicketStatus? status,
        int? categoryId,
        string sortBy = "priority_desc",
        int page = 1)
    {
        var result = await _api.GetPrioritiesAsync(search, priority, status, categoryId, sortBy, page);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePriority(UpdatePriorityInputModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please select a valid priority level.";
            return RedirectAfterUpdate(model.ReturnUrl);
        }

        var result = await _api.UpdatePriorityAsync(model);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectAfterUpdate(model.ReturnUrl);
    }

    private IActionResult RedirectAfterUpdate(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
}

