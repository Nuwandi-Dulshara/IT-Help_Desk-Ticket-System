using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.Enums;

public enum TicketStatus
{
    [Display(Name = "Open")]
    Open = 1,

    [Display(Name = "Assigned")]
    Assigned = 2,

    [Display(Name = "In Progress")]
    InProgress = 3,

    [Display(Name = "Resolved")]
    Resolved = 4,

    [Display(Name = "Closed")]
    Closed = 5,

    [Display(Name = "Reopened")]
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

