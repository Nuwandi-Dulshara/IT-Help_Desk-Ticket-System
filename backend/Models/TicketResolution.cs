using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.Models;

public class TicketResolution
{
    public int Id { get; set; }

    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required]
    [StringLength(300)]
    public string ResolutionSummary { get; set; } = string.Empty;

    [Required]
    [StringLength(4000)]
    public string ResolutionNotes { get; set; } = string.Empty;

    [Required]
    public string ResolvedById { get; set; } = string.Empty;
    public ApplicationUser? ResolvedBy { get; set; }

    public DateTime ResolvedAt { get; set; } = DateTime.UtcNow;

    public string FormattedId => Id.ToString("D3");
}

