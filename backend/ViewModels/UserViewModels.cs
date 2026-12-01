using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Models;

namespace ITHelpDesk.ViewModels;

public class UserListItemViewModel
{
    public string Id { get; init; } = string.Empty;
    public string FormattedId { get; init; } = "000";
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
}

public class UserManagementIndexViewModel
{
    public PagedResult<UserListItemViewModel> Users { get; init; } = new();
    public string? Search { get; init; }
    public string? RoleFilter { get; init; }
    public string? StatusFilter { get; init; }
}

public class UserDetailsViewModel
{
    public ApplicationUser User { get; init; } = null!;
    public string Role { get; init; } = string.Empty;
    public int CreatedTicketsCount { get; init; }
    public int AssignedTicketsCount { get; init; }
    public int ResolvedTicketsCount { get; init; }
}

public class EditUserViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    public string FormattedId { get; set; } = "000";

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Department")]
    public string Department { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role is required.")]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Account Active")]
    public bool IsActive { get; set; } = true;
}

public class ProfileViewModel
{
    public string FormattedId { get; set; } = "000";
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [StringLength(100, MinimumLength = 2)]
    [Display(Name = "Department")]
    public string Department { get; set; } = string.Empty;
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Current password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Current Password")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "New password must be at least {2} characters long.")]
    [DataType(DataType.Password)]
    [Display(Name = "New Password")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your new password.")]
    [DataType(DataType.Password)]
    [Compare("NewPassword", ErrorMessage = "New password and confirmation do not match.")]
    [Display(Name = "Confirm New Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

