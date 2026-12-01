using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;

namespace ITHelpDesk.ViewModels;

public class ResolveTicketViewModel
{
    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required(ErrorMessage = "Resolution summary is required.")]
    [StringLength(300, MinimumLength = 5, ErrorMessage = "Resolution summary must be between 5 and 300 characters.")]
    [Display(Name = "Resolution Summary")]
    public string ResolutionSummary { get; set; } = string.Empty;

    [Required(ErrorMessage = "Resolution notes are required.")]
    [StringLength(4000, MinimumLength = 10, ErrorMessage = "Resolution notes must be between 10 and 4000 characters.")]
    [Display(Name = "Resolution Notes")]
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
    public int TotalResolvedCount { get; init; }
    public int ClosedCount { get; init; }
    public int ReopenedCount { get; init; }
    public int ResolvedTodayCount { get; init; }

    public PagedResult<TicketResolution> Resolutions { get; init; } = new();
    public ResolutionFilterViewModel Filter { get; init; } = new();
    public IReadOnlyList<TicketCategory> Categories { get; init; } = [];
    public IReadOnlyList<ApplicationUser> Resolvers { get; init; } = [];
    public bool ShowTechnicianFilter { get; init; }
}

public class ResolutionDetailsViewModel
{
    public TicketResolution Resolution { get; init; } = null!;
    public Ticket Ticket { get; init; } = null!;
    public IReadOnlyList<TicketHistory> Timeline { get; init; } = [];
}

