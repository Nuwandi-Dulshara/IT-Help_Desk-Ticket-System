using System.Security.Claims;
using ITHelpDesk.Contracts;
using ITHelpDesk.Enums;
using ITHelpDesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/assignments")]
[Authorize]
public class AssignmentsApiController : ControllerBase
{
    private readonly IAssignmentService _assignmentService;

    public AssignmentsApiController(IAssignmentService assignmentService)
    {
        _assignmentService = assignmentService;
    }

    [HttpGet]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetOverview(
        [FromQuery] string? search,
        [FromQuery] string? assignmentState,
        [FromQuery] int? categoryId,
        [FromQuery] TicketPriority? priority,
        [FromQuery] TicketStatus? status,
        [FromQuery] int page = 1)
    {
        var vm = await _assignmentService.GetAssignmentsOverviewAsync(
            search, assignmentState, categoryId, priority, status, page, pageSize: 10);
        return Ok(vm);
    }

    [HttpGet("assigned")]
    [Authorize(Roles = AppRoles.Technician)]
    public async Task<IActionResult> GetAssignedTickets(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] TicketPriority? priority,
        [FromQuery] TicketStatus? status,
        [FromQuery] int page = 1)
    {
        var techId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var vm = await _assignmentService.GetTechnicianAssignedTicketsAsync(
            techId, search, categoryId, priority, status, page, pageSize: 10);
        return Ok(vm);
    }

    [HttpGet("form/{ticketId:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> GetAssignForm(int ticketId)
    {
        var result = await _assignmentService.GetAssignFormAsync(ticketId);
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Cannot assign ticket."));
        return Ok(result.Data);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Assign([FromBody] AssignTicketRequestDto request)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _assignmentService.AssignOrReassignAsync(
            request.TicketId,
            request.TechnicianId,
            request.Notes,
            adminId,
            AppRoles.Admin);

        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (result.IsForbidden) return Forbid();
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to assign ticket."));
        return Ok(new ApiMessageResponse(result.Message ?? "Ticket assigned."));
    }
}

