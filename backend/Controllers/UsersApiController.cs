using ITHelpDesk.Contracts;
using ITHelpDesk.Enums;
using ITHelpDesk.Services;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = AppRoles.Admin)]
public class UsersApiController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersApiController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? search,
        [FromQuery] string? roleFilter,
        [FromQuery] string? statusFilter,
        [FromQuery] int page = 1)
    {
        var vm = await _userService.GetUsersAsync(search, roleFilter, statusFilter, page, pageSize: 10);
        return Ok(vm);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetDetails(string id)
    {
        var vm = await _userService.GetUserDetailsAsync(id);
        return vm is null ? NotFound(new ApiMessageResponse("User account not found.")) : Ok(vm);
    }

    [HttpGet("{id}/edit")]
    public async Task<IActionResult> GetForEdit(string id)
    {
        var vm = await _userService.GetUserForEditAsync(id);
        return vm is null ? NotFound(new ApiMessageResponse("User account not found.")) : Ok(vm);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] EditUserViewModel model)
    {
        model.Id = id;
        var result = await _userService.UpdateUserAsync(model);
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "User not found."));
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to update user."));
        return Ok(new ApiMessageResponse(result.Message ?? "User updated."));
    }

    [HttpPut("{id}/role")]
    public async Task<IActionResult> ChangeRole(string id, [FromBody] ChangeRoleRequestDto request)
    {
        var result = await _userService.ChangeUserRoleAsync(id, request.NewRole);
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "User not found."));
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to change role."));
        return Ok(new ApiMessageResponse(result.Message ?? "Role updated."));
    }

    [HttpPut("{id}/activate")]
    public async Task<IActionResult> Activate(string id)
    {
        var result = await _userService.SetAccountStatusAsync(id, activate: true);
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "User not found."));
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to activate account."));
        return Ok(new ApiMessageResponse(result.Message ?? "Account activated."));
    }

    [HttpPut("{id}/deactivate")]
    public async Task<IActionResult> Deactivate(string id)
    {
        var result = await _userService.SetAccountStatusAsync(id, activate: false);
        if (result.IsNotFound) return NotFound(new ApiMessageResponse(result.Message ?? "User not found."));
        if (!result.Succeeded) return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to deactivate account."));
        return Ok(new ApiMessageResponse(result.Message ?? "Account deactivated."));
    }
}

