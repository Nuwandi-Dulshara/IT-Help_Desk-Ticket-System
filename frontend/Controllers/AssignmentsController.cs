using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize]
public class AssignmentsController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public AssignmentsController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Index(
        string? search,
        string? assignmentState,
        int? categoryId,
        TicketPriority? priority,
        TicketStatus? status,
        int page = 1)
    {
        var result = await _api.GetAssignmentsAsync(search, assignmentState, categoryId, priority, status, page);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Assign(int id)
    {
        var result = await _api.GetAssignFormAsync(id);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        return View(result.Data);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Assign(AssignTicketViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var reload = await _api.GetAssignFormAsync(model.TicketId);
            if (!reload.Succeeded || reload.Data is null)
            {
                return await HandleFailureAsync(reload, () => RedirectToAction(nameof(Index)));
            }
            reload.Data.TechnicianId = model.TechnicianId;
            reload.Data.Notes = model.Notes;
            return View(reload.Data);
        }

        var result = await _api.AssignTicketAsync(model.TicketId, model.TechnicianId, model.Notes);
        if (result.IsUnauthorized || result.IsForbidden)
        {
            return await HandleFailureAsync(result, () => RedirectToAction(nameof(Index)));
        }

        if (!result.Succeeded)
        {
            var reload = await _api.GetAssignFormAsync(model.TicketId);
            if (!reload.Succeeded || reload.Data is null)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, result.Message ?? "Unable to assign ticket.");
            reload.Data.TechnicianId = model.TechnicianId;
            reload.Data.Notes = model.Notes;
            return View(reload.Data);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Technician)]
    public async Task<IActionResult> AssignedTickets(
        string? search,
        int? categoryId,
        TicketPriority? priority,
        TicketStatus? status,
        int page = 1)
    {
        var result = await _api.GetAssignedTicketsAsync(search, categoryId, priority, status, page);
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Dashboard"));
        }

        return View(result.Data);
    }
}

