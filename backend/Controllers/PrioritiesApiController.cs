using System.Security.Claims;
using ITHelpDesk.Contracts;
using ITHelpDesk.Enums;
using ITHelpDesk.Services;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/priorities")]
[Authorize(Roles = AppRoles.Admin)]
public class PrioritiesApiController : ControllerBase
{
    private readonly IPriorityService _priorityService;

    public PrioritiesApiController(IPriorityService priorityService)
    {
        _priorityService = priorityService;
    }

    [HttpGet]
    public async Task<IActionResult> GetOverview(
        [FromQuery] string? search,
        [FromQuery] TicketPriority? priority,
        [FromQuery] TicketStatus? status,
        [FromQuery] int? categoryId,
        [FromQuery] string sortBy = "priority_desc",
        [FromQuery] int page = 1)
    {
        var vm = await _priorityService.GetPriorityOverviewAsync(
            search, priority, status, categoryId, sortBy, page, pageSize: 10);
        return Ok(vm);
    }

    [HttpPut]
    public async Task<IActionResult> UpdatePriority([FromBody] UpdatePriorityInputModel model)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _priorityService.UpdatePriorityAsync(
            model.TicketId,
            model.NewPriority,
            model.Notes,
            adminId,
            AppRoles.Admin);

        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to update priority."));
        return Ok(new ApiMessageResponse(result.Message ?? "Priority updated."));
    }
}

