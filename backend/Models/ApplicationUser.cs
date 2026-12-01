using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ITHelpDesk.Models;

public class ApplicationUser : IdentityUser
{
    public int DisplayNumber { get; set; }

    [Required]
    [StringLength(120)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string Department { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<TicketHistory> HistoryEntries { get; set; } = new List<TicketHistory>();
    public ICollection<TicketResolution> Resolutions { get; set; } = new List<TicketResolution>();

    public string FormattedId => DisplayNumber > 0 ? DisplayNumber.ToString("D3") : "000";
}

