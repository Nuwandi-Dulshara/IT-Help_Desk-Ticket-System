using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize]
public class TicketsController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public TicketsController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Index([FromQuery] TicketFilterViewModel filter)
    {
        var result = await _api.GetAllTicketsAsync(filter);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> MyTickets([FromQuery] TicketFilterViewModel filter)
    {
        var result = await _api.GetMyTicketsAsync(filter);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var result = await _api.GetTicketDetailsAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, RedirectToDefaultList);
        }

        return View(result.Data);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var catsResult = await _api.GetAllCategoriesAsync();
        if (catsResult.IsUnauthorized)
        {
            return await HandleFailureAsync(catsResult, RedirectToDefaultList);
        }

        return View(new CreateTicketViewModel
        {
            Categories = catsResult.Data ?? [],
            Priority = TicketPriority.Medium
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateTicketViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = (await _api.GetAllCategoriesAsync()).Data ?? [];
            return View(model);
        }

        var result = await _api.CreateTicketAsync(model);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, RedirectToDefaultList);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Unable to create ticket.");
            model.Categories = (await _api.GetAllCategoriesAsync()).Data ?? [];
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToDefaultList();
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var result = await _api.GetTicketForEditAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, RedirectToDefaultList);
        }

        return View(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, EditTicketViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.Categories = (await _api.GetAllCategoriesAsync()).Data ?? [];
            return View(model);
        }

        var result = await _api.UpdateTicketAsync(id, model);
        if (result.IsUnauthorized || result.IsForbidden || result.IsNotFound)
        {
            return await HandleFailureAsync(result, RedirectToDefaultList);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message ?? "Unable to update ticket.");
            model.Categories = (await _api.GetAllCategoriesAsync()).Data ?? [];
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _api.DeleteTicketAsync(id);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> StartProgress(int id, string? notes, string? returnUrl)
    {
        var result = await _api.StartProgressAsync(id, notes);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Details), new { id }));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Close(int id, string? notes)
    {
        var result = await _api.CloseTicketAsync(id, notes);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Details), new { id }));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Reopen(ReopenTicketViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please provide a valid reason (at least 5 characters) to reopen the ticket.";
            return RedirectToAction(nameof(Details), new { id = model.TicketId });
        }

        var result = await _api.ReopenTicketAsync(model.TicketId, model.Reason);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Details), new { id = model.TicketId }));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.TicketId });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatus newStatus, string? notes)
    {
        if (newStatus == TicketStatus.Resolved && string.IsNullOrWhiteSpace(notes))
        {
            return RedirectToAction("Resolve", "History", new { id });
        }

        var result = await _api.ChangeTicketStatusAsync(id, newStatus, notes);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Details), new { id }));
        }

        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    private IActionResult RedirectToDefaultList() =>
        User.IsInRole(AppRoles.Admin) ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(MyTickets));
}

