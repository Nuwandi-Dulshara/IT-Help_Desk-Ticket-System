using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.Frontend.Models;

public enum TicketPriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum TicketStatus
{
    Open = 1,
    Assigned = 2,
    InProgress = 3,
    Resolved = 4,
    Closed = 5,
    Reopened = 6
}

public static class TicketStatusExtensions
{
    public static string ToDisplayName(this TicketStatus status) => status switch
    {
        TicketStatus.InProgress => "In Progress",
        _ => status.ToString()
    };
}

public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Technician = "Technician";
    public const string Employee = "Employee";
    public static readonly string[] All = [Admin, Technician, Employee];
}

public static class TicketActionTypes
{
    public const string Created = "Ticket Created";
    public const string Updated = "Ticket Updated";
    public const string Assigned = "Initial Assignment";
    public const string Reassigned = "Technician Reassigned";
    public const string PriorityChanged = "Priority Changed";
    public const string StatusChanged = "Status Changed";
    public const string Resolved = "Ticket Resolved";
    public const string Closed = "Ticket Closed";
    public const string Reopened = "Ticket Reopened";
    public const string Deleted = "Ticket Deleted";
}

public class ApplicationUser
{
    public string Id { get; set; } = string.Empty;
    public int DisplayNumber { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Department { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public string FormattedId => DisplayNumber > 0 ? DisplayNumber.ToString("D3") : "000";
}

public class TicketCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string FormattedId => Id.ToString("D3");
}

public class Ticket
{
    public int Id { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public TicketCategory? Category { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }
    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? AssignedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string FormattedId => Id.ToString("D3");
}

public class TicketHistory
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public string ActionType { get; set; } = string.Empty;
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public string? Notes { get; set; }
    public string ChangedById { get; set; } = string.Empty;
    public ApplicationUser? ChangedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public string FormattedId => Id.ToString("D3");
}

public class TicketResolution
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }
    public string ResolutionSummary { get; set; } = string.Empty;
    public string ResolutionNotes { get; set; } = string.Empty;
    public string ResolvedById { get; set; } = string.Empty;
    public ApplicationUser? ResolvedBy { get; set; }
    public DateTime ResolvedAt { get; set; }
    public string FormattedId => Id.ToString("D3");
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = [];
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public int StartItem => TotalCount == 0 ? 0 : ((PageNumber - 1) * PageSize) + 1;
    public int EndItem => Math.Min(PageNumber * PageSize, TotalCount);
}

public class PaginationViewModel
{
    public int PageNumber { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public int TotalCount { get; init; }
    public int StartItem { get; init; }
    public int EndItem { get; init; }
    public string ActionName { get; init; } = "Index";
    public string? ControllerName { get; init; }
    public Dictionary<string, string?> RouteValues { get; init; } = new();
}

public class EmptyStateViewModel
{
    public string Icon { get; init; } = "bi-inbox";
    public string Title { get; init; } = "No records found";
    public string Description { get; init; } = "There are no items matching your current criteria.";
    public string? ActionText { get; init; }
    public string? ActionUrl { get; init; }
}

public record BreadcrumbItem(string Label, string? Url = null, bool IsActive = false);

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

public record ApiMessageDto(string? Message);

public record AuthUserDto(
    string Id,
    string FormattedId,
    string FullName,
    string Email,
    string Department,
    string Role,
    string Token);

