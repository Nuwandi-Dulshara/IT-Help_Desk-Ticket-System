using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.Frontend.Models;

public class CategoryListItemViewModel
{
    public int Id { get; set; }
    public string FormattedId => Id.ToString("D3");
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int ActiveTicketCount { get; set; }
}

public class CategoryIndexViewModel
{
    public PagedResult<CategoryListItemViewModel> Categories { get; set; } = new();
    public string? Search { get; set; }
    public DateTime? CreatedDate { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }
}

public class CategoryDetailsViewModel
{
    public TicketCategory Category { get; set; } = new();
    public int TotalTicketCount { get; set; }
    public IReadOnlyList<Ticket> RecentTickets { get; set; } = [];
}

public class TicketFilterViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public TicketPriority? Priority { get; set; }
    public TicketStatus? Status { get; set; }
    public string? TechnicianId { get; set; }
    public DateTime? CreatedDate { get; set; }
    public string SortBy { get; set; } = "newest";
    public int Page { get; set; } = 1;
}

public class TicketIndexViewModel
{
    public PagedResult<Ticket> Tickets { get; set; } = new();
    public TicketFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
    public IReadOnlyList<ApplicationUser> Technicians { get; set; } = [];
    public bool IsAllTickets { get; set; }
}

public class CreateTicketViewModel
{
    [Required(ErrorMessage = "Ticket subject is required.")]
    [StringLength(200, MinimumLength = 4, ErrorMessage = "Subject must be between 4 and 200 characters.")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 4000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid category.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please select a priority level.")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
}

public class EditTicketViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ticket subject is required.")]
    [StringLength(200, MinimumLength = 4, ErrorMessage = "Subject must be between 4 and 200 characters.")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 4000 characters.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid category.")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please select a priority level.")]
    public TicketPriority Priority { get; set; }

    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
}

public class TicketDetailsViewModel
{
    public Ticket Ticket { get; set; } = new();
    public IReadOnlyList<TicketHistory> Timeline { get; set; } = [];
    public IReadOnlyList<TicketResolution> Resolutions { get; set; } = [];
    public bool CanEdit { get; set; }
    public bool CanAssign { get; set; }
    public bool CanChangePriority { get; set; }
    public bool CanStartProgress { get; set; }
    public bool CanResolve { get; set; }
    public bool CanClose { get; set; }
    public bool CanReopen { get; set; }
    public bool CanDelete { get; set; }
    public IReadOnlyList<TicketStatus> AllowedNextStatuses { get; set; } = [];
}

public class ReopenTicketViewModel
{
    public int TicketId { get; set; }

    [Required(ErrorMessage = "Please provide a reason for reopening this ticket.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Reason must be between 5 and 1000 characters.")]
    public string Reason { get; set; } = string.Empty;
}

public class AssignmentIndexViewModel
{
    public int UnassignedCount { get; set; }
    public int AssignedCount { get; set; }
    public int ActiveTechniciansCount { get; set; }
    public int InProgressCount { get; set; }
    public PagedResult<Ticket> Tickets { get; set; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
    public IReadOnlyList<ApplicationUser> ActiveTechnicians { get; set; } = [];
    public string? Search { get; set; }
    public string? AssignmentState { get; set; }
    public int? CategoryId { get; set; }
    public TicketPriority? Priority { get; set; }
    public TicketStatus? Status { get; set; }
}

public class AssignTicketViewModel
{
    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required(ErrorMessage = "Please select an active technician.")]
    public string TechnicianId { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Notes { get; set; }

    public IReadOnlyList<ApplicationUser> ActiveTechnicians { get; set; } = [];
    public bool IsReassignment => !string.IsNullOrEmpty(Ticket?.AssignedToId);
}

public class AssignedTicketsViewModel
{
    public PagedResult<Ticket> Tickets { get; set; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public TicketPriority? Priority { get; set; }
    public TicketStatus? Status { get; set; }
}

public class PriorityIndexViewModel
{
    public int LowCount { get; set; }
    public int MediumCount { get; set; }
    public int HighCount { get; set; }
    public int CriticalCount { get; set; }
    public PagedResult<Ticket> Tickets { get; set; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
    public string? Search { get; set; }
    public TicketPriority? Priority { get; set; }
    public TicketStatus? Status { get; set; }
    public int? CategoryId { get; set; }
    public string SortBy { get; set; } = "priority_desc";
}

public class UpdatePriorityInputModel
{
    [Required]
    public int TicketId { get; set; }

    [Required]
    public TicketPriority NewPriority { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ResolveTicketViewModel
{
    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required(ErrorMessage = "Resolution summary is required.")]
    [StringLength(300, MinimumLength = 5)]
    public string ResolutionSummary { get; set; } = string.Empty;

    [Required(ErrorMessage = "Resolution notes are required.")]
    [StringLength(4000, MinimumLength = 10)]
    public string ResolutionNotes { get; set; } = string.Empty;
}

public class ResolutionFilterViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? ResolvedById { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public TicketStatus? Status { get; set; }
    public int Page { get; set; } = 1;
}

public class ResolutionHistoryIndexViewModel
{
    public int TotalResolvedCount { get; set; }
    public int ClosedCount { get; set; }
    public int ReopenedCount { get; set; }
    public int ResolvedTodayCount { get; set; }
    public PagedResult<TicketResolution> Resolutions { get; set; } = new();
    public ResolutionFilterViewModel Filter { get; set; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
    public IReadOnlyList<ApplicationUser> Resolvers { get; set; } = [];
    public bool ShowTechnicianFilter { get; set; }
}

public class ResolutionDetailsViewModel
{
    public TicketResolution Resolution { get; set; } = new();
    public Ticket Ticket { get; set; } = new();
    public IReadOnlyList<TicketHistory> Timeline { get; set; } = [];
}

public class DashboardChartData
{
    public string[] StatusLabels { get; set; } = [];
    public int[] StatusCounts { get; set; } = [];
    public string[] PriorityLabels { get; set; } = [];
    public int[] PriorityCounts { get; set; } = [];
    public string[] WeeklyLabels { get; set; } = [];
    public int[] WeeklyCreated { get; set; } = [];
    public int[] WeeklyResolved { get; set; } = [];
    public string[] CategoryLabels { get; set; } = [];
    public int[] CategoryCounts { get; set; } = [];
    public string[]? TechnicianNames { get; set; }
    public int[]? TechnicianActiveCounts { get; set; }
    public int[]? TechnicianResolvedCounts { get; set; }
}

public class DashboardViewModel
{
    public string UserFullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsAdmin { get; set; }
    public bool IsTechnician { get; set; }
    public int TotalTickets { get; set; }
    public int OpenTickets { get; set; }
    public int AssignedTickets { get; set; }
    public int InProgressTickets { get; set; }
    public int ResolvedTickets { get; set; }
    public int ClosedTickets { get; set; }
    public int ReopenedTickets { get; set; }
    public int HighPriorityTickets { get; set; }
    public int CriticalTickets { get; set; }
    public DashboardChartData Charts { get; set; } = new();
    public IReadOnlyList<Ticket> RecentTickets { get; set; } = [];
    public IReadOnlyList<TicketHistory> RecentActivity { get; set; } = [];
}

public class UserListItemViewModel
{
    public string Id { get; set; } = string.Empty;
    public string FormattedId { get; set; } = "000";
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class UserManagementIndexViewModel
{
    public PagedResult<UserListItemViewModel> Users { get; set; } = new();
    public string? Search { get; set; }
    public string? RoleFilter { get; set; }
    public string? StatusFilter { get; set; }
}

public class UserDetailsViewModel
{
    public ApplicationUser User { get; set; } = new();
    public string Role { get; set; } = string.Empty;
    public int CreatedTicketsCount { get; set; }
    public int AssignedTicketsCount { get; set; }
    public int ResolvedTicketsCount { get; set; }
}

public class EditUserViewModel
{
    [Required]
    public string Id { get; set; } = string.Empty;

    public string FormattedId { get; set; } = "000";

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string Department { get; set; } = string.Empty;

    [Required(ErrorMessage = "Role is required.")]
    public string Role { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

public class ProfileViewModel
{
    public string FormattedId { get; set; } = "000";
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required.")]
    [StringLength(100, MinimumLength = 2)]
    public string Department { get; set; } = string.Empty;
}

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Current password is required.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "New password is required.")]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm your new password.")]
    [DataType(DataType.Password)]
    [Compare("NewPassword", ErrorMessage = "New password and confirmation do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

