using System.Security.Claims;
using ITHelpDesk.Contracts;
using ITHelpDesk.Enums;
using ITHelpDesk.Services;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public class TicketsApiController : ControllerBase
{
    private readonly ITicketService _ticketService;
    private readonly ITicketStatusService _statusService;

    public TicketsApiController(ITicketService ticketService, ITicketStatusService statusService)
    {
        _ticketService = ticketService;
        _statusService = statusService;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAll([FromQuery] TicketFilterViewModel filter)
    {
        var vm = await _ticketService.GetAllTicketsAsync(filter, pageSize: 10);
        return Ok(vm);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyTickets([FromQuery] TicketFilterViewModel filter)
    {
        var vm = await _ticketService.GetMyTicketsAsync(GetUserId(), filter, pageSize: 10);
        return Ok(vm);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetDetails(int id)
    {
        var result = await _ticketService.GetTicketDetailsAsync(id, GetUserId(), GetUserRole());
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (result.IsForbidden) return Forbid();
        return Ok(result.Data);
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> GetForEdit(int id)
    {
        var result = await _ticketService.GetTicketForEditAsync(id, GetUserId(), GetUserRole());
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (result.IsForbidden) return Forbid();
        return Ok(result.Data);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTicketViewModel model)
    {
        var result = await _ticketService.CreateTicketAsync(model, GetUserId());
        if (!result.Succeeded)
        {
            return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to create ticket."));
        }

        return CreatedAtAction(nameof(GetDetails), new { id = result.Data!.Id }, new ApiMessageResponse(result.Message ?? "Ticket created."));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] EditTicketViewModel model)
    {
        model.Id = id;
        var result = await _ticketService.UpdateTicketAsync(model, GetUserId(), GetUserRole());
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (result.IsForbidden) return Forbid();
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to update ticket."));
        return Ok(new ApiMessageResponse(result.Message ?? "Ticket updated."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _ticketService.SoftDeleteTicketAsync(id, GetUserId());
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to delete ticket."));
        return Ok(new ApiMessageResponse(result.Message ?? "Ticket deleted."));
    }

    [HttpPost("{id:int}/start-progress")]
    public async Task<IActionResult> StartProgress(int id, [FromBody] StatusTransitionRequestDto? request)
    {
        var result = await _statusService.StartProgressAsync(id, GetUserId(), GetUserRole(), request?.Notes);
        return MapResult(result);
    }

    [HttpPost("{id:int}/close")]
    public async Task<IActionResult> Close(int id, [FromBody] StatusTransitionRequestDto? request)
    {
        var result = await _statusService.CloseTicketAsync(id, GetUserId(), GetUserRole(), request?.Notes);
        return MapResult(result);
    }

    [HttpPost("{id:int}/reopen")]
    public async Task<IActionResult> Reopen(int id, [FromBody] ReopenTicketViewModel request)
    {
        var result = await _statusService.ReopenTicketAsync(id, request.Reason, GetUserId(), GetUserRole());
        return MapResult(result);
    }

    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> ChangeStatus(int id, [FromBody] StatusTransitionRequestDto request)
    {
        var result = await _statusService.ChangeStatusAsync(id, request.NewStatus, GetUserId(), GetUserRole(), request.Notes);
        return MapResult(result);
    }

    private IActionResult MapResult(ServiceResult result)
    {
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (result.IsForbidden) return Forbid();
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Operation failed."));
        return Ok(new ApiMessageResponse(result.Message ?? "Operation succeeded."));
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private string GetUserRole()
    {
        if (User.IsInRole(AppRoles.Admin)) return AppRoles.Admin;
        if (User.IsInRole(AppRoles.Technician)) return AppRoles.Technician;
        return AppRoles.Employee;
    }
}

