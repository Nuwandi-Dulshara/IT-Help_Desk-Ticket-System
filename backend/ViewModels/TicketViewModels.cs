using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;

namespace ITHelpDesk.ViewModels;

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
    public PagedResult<Ticket> Tickets { get; init; } = new();
    public TicketFilterViewModel Filter { get; init; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; init; } = [];
    public IReadOnlyList<ApplicationUser> Technicians { get; init; } = [];
    public bool IsAllTickets { get; init; }
}

public class CreateTicketViewModel
{
    [Required(ErrorMessage = "Ticket subject is required.")]
    [StringLength(200, MinimumLength = 4, ErrorMessage = "Subject must be between 4 and 200 characters.")]
    [Display(Name = "Ticket Subject")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 4000 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please select a priority level.")]
    [Display(Name = "Priority")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
}

public class EditTicketViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ticket subject is required.")]
    [StringLength(200, MinimumLength = 4, ErrorMessage = "Subject must be between 4 and 200 characters.")]
    [Display(Name = "Ticket Subject")]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Description must be between 10 and 4000 characters.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a category.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a valid category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Please select a priority level.")]
    [Display(Name = "Priority")]
    public TicketPriority Priority { get; set; }

    public IReadOnlyList<TicketCategory> Categories { get; set; } = [];
}

public class TicketDetailsViewModel
{
    public Ticket Ticket { get; init; } = null!;
    public IReadOnlyList<TicketHistory> Timeline { get; init; } = [];
    public IReadOnlyList<TicketResolution> Resolutions { get; init; } = [];
    public TicketResolution? LatestResolution => Resolutions.FirstOrDefault();

    public bool CanEdit { get; init; }
    public bool CanAssign { get; init; }
    public bool CanChangePriority { get; init; }
    public bool CanStartProgress { get; init; }
    public bool CanResolve { get; init; }
    public bool CanClose { get; init; }
    public bool CanReopen { get; init; }
    public bool CanDelete { get; init; }
    public IReadOnlyList<TicketStatus> AllowedNextStatuses { get; init; } = [];
}

public class ReopenTicketViewModel
{
    public int TicketId { get; set; }

    [Required(ErrorMessage = "Please provide a reason for reopening this ticket.")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Reason must be between 5 and 1000 characters.")]
    public string Reason { get; set; } = string.Empty;
}

