using ITHelpDesk.Data;
using ITHelpDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface IHistoryService
{
    TicketHistory CreateEntry(
        int ticketId,
        string actionType,
        string changedById,
        string? previousValue = null,
        string? newValue = null,
        string? notes = null);

    Task<IReadOnlyList<TicketHistory>> GetTicketTimelineAsync(int ticketId);
}

public class HistoryService : IHistoryService
{
    private readonly ApplicationDbContext _context;

    public HistoryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public TicketHistory CreateEntry(
        int ticketId,
        string actionType,
        string changedById,
        string? previousValue = null,
        string? newValue = null,
        string? notes = null)
    {
        var history = new TicketHistory
        {
            TicketId = ticketId,
            ActionType = actionType,
            PreviousValue = previousValue,
            NewValue = newValue,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            ChangedById = changedById,
            CreatedAt = DateTime.UtcNow
        };

        _context.TicketHistories.Add(history);
        return history;
    }

    public async Task<IReadOnlyList<TicketHistory>> GetTicketTimelineAsync(int ticketId)
    {
        return await _context.TicketHistories
            .AsNoTracking()
            .Include(h => h.ChangedBy)
            .Where(h => h.TicketId == ticketId)
            .OrderByDescending(h => h.CreatedAt)
            .ThenByDescending(h => h.Id)
            .ToListAsync();
    }
}
