using System.Security.Claims;
using ITHelpDesk.Contracts;
using ITHelpDesk.Enums;
using ITHelpDesk.Services;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/history")]
[Authorize]
public class HistoryApiController : ControllerBase
{
    private readonly IResolutionService _resolutionService;

    public HistoryApiController(IResolutionService resolutionService)
    {
        _resolutionService = resolutionService;
    }

    [HttpGet]
    public async Task<IActionResult> GetHistory([FromQuery] ResolutionFilterViewModel filter)
    {
        var vm = await _resolutionService.GetResolutionHistoryAsync(filter, GetUserId(), GetUserRole(), pageSize: 10);
        return Ok(vm);
    }

    [HttpGet("resolve/{ticketId:int}")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Technician}")]
    public async Task<IActionResult> GetResolveForm(int ticketId)
    {
        var result = await _resolutionService.GetResolveFormAsync(ticketId, GetUserId(), GetUserRole());
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (result.IsForbidden) return Forbid();
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Cannot resolve ticket."));
        return Ok(result.Data);
    }

    [HttpPost("resolve")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Technician}")]
    public async Task<IActionResult> Resolve([FromBody] ResolveTicketViewModel model)
    {
        var result = await _resolutionService.ResolveTicketAsync(model, GetUserId(), GetUserRole());
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Ticket not found."));
        if (result.IsForbidden) return Forbid();
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to resolve ticket."));
        return Ok(new ApiMessageResponse(result.Message ?? "Ticket resolved."));
    }

    [HttpGet("resolutions/{id:int}")]
    public async Task<IActionResult> GetResolutionDetails(int id)
    {
        var result = await _resolutionService.GetResolutionDetailsAsync(id, GetUserId(), GetUserRole());
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "Resolution not found."));
        if (result.IsForbidden) return Forbid();
        return Ok(result.Data);
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private string GetUserRole()
    {
        if (User.IsInRole(AppRoles.Admin)) return AppRoles.Admin;
        if (User.IsInRole(AppRoles.Technician)) return AppRoles.Technician;
        return AppRoles.Employee;
    }
}

