using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;

namespace ITHelpDesk.ViewModels;

public class AssignmentIndexViewModel
{
    public int UnassignedCount { get; init; }
    public int AssignedCount { get; init; }
    public int ActiveTechniciansCount { get; init; }
    public int InProgressCount { get; init; }

    public PagedResult<Ticket> Tickets { get; init; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; init; } = [];
    public IReadOnlyList<ApplicationUser> ActiveTechnicians { get; init; } = [];

    public string? Search { get; init; }
    public string? AssignmentState { get; init; }
    public int? CategoryId { get; init; }
    public TicketPriority? Priority { get; init; }
    public TicketStatus? Status { get; init; }
}

public class AssignTicketViewModel
{
    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required(ErrorMessage = "Please select an active technician.")]
    [Display(Name = "Select Technician")]
    public string TechnicianId { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Assignment notes cannot exceed 1000 characters.")]
    [Display(Name = "Assignment Notes (Optional)")]
    public string? Notes { get; set; }

    public IReadOnlyList<ApplicationUser> ActiveTechnicians { get; set; } = [];

    public bool IsReassignment => !string.IsNullOrEmpty(Ticket?.AssignedToId);
}

public class AssignedTicketsViewModel
{
    public PagedResult<Ticket> Tickets { get; init; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; init; } = [];
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public TicketPriority? Priority { get; init; }
    public TicketStatus? Status { get; init; }
}

