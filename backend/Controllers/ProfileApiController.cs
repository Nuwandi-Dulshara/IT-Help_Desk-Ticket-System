using System.Security.Claims;
using ITHelpDesk.Authentication;
using ITHelpDesk.Contracts;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.Services;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileApiController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IApiTokenService _tokenService;

    public ProfileApiController(
        IUserService userService,
        UserManager<ApplicationUser> userManager,
        IApiTokenService tokenService)
    {
        _userService = userService;
        _userManager = userManager;
        _tokenService = tokenService;
    }

    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var vm = await _userService.GetProfileAsync(userId);
        return vm is null ? NotFound() : Ok(vm);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] ProfileViewModel model)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _userService.UpdateProfileAsync(userId, model);
        if (!result.Succeeded)
        {
            return BadRequest(new ApiMessageResponse(result.Message ?? "Unable to update profile."));
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Unauthorized();
        }

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? AppRoles.Employee;
        var token = _tokenService.CreateToken(user, role, rememberMe: false);

        return Ok(new AuthUserDto(user.Id, user.FormattedId, user.FullName, user.Email ?? string.Empty, user.Department, role, token));
    }
}

