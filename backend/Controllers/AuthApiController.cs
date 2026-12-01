using System.Security.Claims;
using ITHelpDesk.Authentication;
using ITHelpDesk.Contracts;
using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IApiTokenService _tokenService;

    public AuthApiController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IApiTokenService tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var email = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null)
        {
            return Unauthorized(new ApiMessageResponse("Invalid email address or password."));
        }

        if (!user.IsActive)
        {
            return Unauthorized(new ApiMessageResponse("Your account is currently inactive. Please contact an IT Administrator."));
        }

        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (signInResult.IsLockedOut)
        {
            return Unauthorized(new ApiMessageResponse("This account has been temporarily locked due to multiple failed login attempts."));
        }

        if (!signInResult.Succeeded)
        {
            return Unauthorized(new ApiMessageResponse("Invalid email address or password."));
        }

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? AppRoles.Employee;
        var token = _tokenService.CreateToken(user, role, request.RememberMe);

        return Ok(new AuthUserDto(user.Id, user.FormattedId, user.FullName, user.Email ?? email, user.Department, role, token));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequestDto request)
    {
        var email = request.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return BadRequest(new ApiMessageResponse("An account with this email address already exists."));
        }

        var nextDisplayNumber = (await _context.Users.MaxAsync(u => (int?)u.DisplayNumber) ?? 0) + 1;
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = request.FullName.Trim(),
            Department = request.Department.Trim(),
            IsActive = true,
            DisplayNumber = nextDisplayNumber,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var message = string.Join(" ", result.Errors.Select(e => e.Description));
            return BadRequest(new ApiMessageResponse(message));
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Employee);
        var token = _tokenService.CreateToken(user, AppRoles.Employee, rememberMe: false);

        return Created("/api/auth/me", new AuthUserDto(
            user.Id,
            user.FormattedId,
            user.FullName,
            user.Email,
            user.Department,
            AppRoles.Employee,
            token));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? AppRoles.Employee;
        var token = _tokenService.CreateToken(user, role, rememberMe: false);

        return Ok(new AuthUserDto(user.Id, user.FormattedId, user.FullName, user.Email ?? string.Empty, user.Department, role, token));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Unauthorized();
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new ApiMessageResponse(string.Join(" ", result.Errors.Select(e => e.Description))));
        }

        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? AppRoles.Employee;
        var freshToken = _tokenService.CreateToken(user, role, rememberMe: false);

        return Ok(new AuthUserDto(user.Id, user.FormattedId, user.FullName, user.Email ?? string.Empty, user.Department, role, freshToken));
    }
}

