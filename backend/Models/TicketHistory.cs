using System.ComponentModel.DataAnnotations;

namespace ITHelpDesk.Models;

public class TicketHistory
{
    public int Id { get; set; }

    public int TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    [Required]
    [StringLength(100)]
    public string ActionType { get; set; } = string.Empty;

    [StringLength(500)]
    public string? PreviousValue { get; set; }

    [StringLength(500)]
    public string? NewValue { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }

    [Required]
    public string ChangedById { get; set; } = string.Empty;
    public ApplicationUser? ChangedBy { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FormattedId => Id.ToString("D3");
}

