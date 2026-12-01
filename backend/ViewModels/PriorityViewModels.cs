using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;

namespace ITHelpDesk.ViewModels;

public class PriorityIndexViewModel
{
    public int LowCount { get; init; }
    public int MediumCount { get; init; }
    public int HighCount { get; init; }
    public int CriticalCount { get; init; }

    public PagedResult<Ticket> Tickets { get; init; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; init; } = [];

    public string? Search { get; init; }
    public TicketPriority? Priority { get; init; }
    public TicketStatus? Status { get; init; }
    public int? CategoryId { get; init; }
    public string SortBy { get; init; } = "priority_desc";
}

public class UpdatePriorityInputModel
{
    [Required]
    public int TicketId { get; set; }

    [Required(ErrorMessage = "Please select a valid priority level.")]
    public TicketPriority NewPriority { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public string? ReturnUrl { get; set; }
}

