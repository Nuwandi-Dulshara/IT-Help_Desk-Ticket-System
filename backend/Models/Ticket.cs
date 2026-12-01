using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Enums;

namespace ITHelpDesk.Models;

public class Ticket
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public TicketCategory? Category { get; set; }

    [Required]
    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser? CreatedBy { get; set; }

    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public DateTime? AssignedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public ICollection<TicketHistory> History { get; set; } = new List<TicketHistory>();
    public ICollection<TicketResolution> Resolutions { get; set; } = new List<TicketResolution>();

    public string FormattedId => Id.ToString("D3");
}

