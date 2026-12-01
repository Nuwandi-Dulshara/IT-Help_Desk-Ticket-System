using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Enums;

namespace ITHelpDesk.Contracts;

public record ApiMessageResponse(string Message);

public record AuthUserDto(
    string Id,
    string FormattedId,
    string FullName,
    string Email,
    string Department,
    string Role,
    string Token);

public class LoginRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class RegisterRequestDto
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 2)]
    public string Department { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public class ChangePasswordRequestDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;
}

public class StatusTransitionRequestDto
{
    public TicketStatus NewStatus { get; set; }
    public string? Notes { get; set; }
}

public class AssignTicketRequestDto
{
    [Required]
    public int TicketId { get; set; }

    [Required]
    public string TechnicianId { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }
}

public class ChangeRoleRequestDto
{
    [Required]
    public string NewRole { get; set; } = string.Empty;
}

