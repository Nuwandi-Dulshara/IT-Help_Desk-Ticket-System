using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize]
public class HistoryController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public HistoryController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ResolutionFilterViewModel filter)
    {
        var result = await _api.GetResolutionHistoryAsync(filter);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Technician}")]
    public async Task<IActionResult> Resolve(int id)
    {
        var result = await _api.GetResolveFormAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Details", "Tickets", new { id }));
        }

        return View(result.Data);
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Technician}")]
    public async Task<IActionResult> Resolve(ResolveTicketViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var reload = await _api.GetResolveFormAsync(model.TicketId);
            if (reload.Data is not null) model.Ticket = reload.Data.Ticket;
            return View(model);
        }

        var result = await _api.ResolveTicketAsync(model);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Unable to resolve ticket.");
            var reload = await _api.GetResolveFormAsync(model.TicketId);
            if (reload.Data is not null) model.Ticket = reload.Data.Ticket;
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction("Details", "Tickets", new { id = model.TicketId });
    }

    [HttpGet]
    public async Task<IActionResult> ResolutionDetails(int id)
    {
        var result = await _api.GetResolutionDetailsAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        return View(result.Data);
    }
}

