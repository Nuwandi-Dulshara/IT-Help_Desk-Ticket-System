using ITHelpDesk.Authorization;
using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface ITicketStatusService
{
    Task<ServiceResult> StartProgressAsync(int ticketId, string userId, string role, string? notes = null);
    Task<ServiceResult> CloseTicketAsync(int ticketId, string userId, string role, string? notes = null);
    Task<ServiceResult> ReopenTicketAsync(int ticketId, string reason, string userId, string role);
    Task<ServiceResult> ChangeStatusAsync(int ticketId, TicketStatus newStatus, string userId, string role, string? notes = null);
}

public class TicketStatusService : ITicketStatusService
{
    private readonly ApplicationDbContext _context;
    private readonly IHistoryService _historyService;

    public TicketStatusService(ApplicationDbContext context, IHistoryService historyService)
    {
        _context = context;
        _historyService = historyService;
    }

    public async Task<ServiceResult> StartProgressAsync(int ticketId, string userId, string role, string? notes = null)
    {
        var ticket = await _context.ActiveTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found.");
        }

        if (ticket.Status != TicketStatus.Assigned)
        {
            return ServiceResult.Failure($"Cannot start progress on a ticket with status '{ticket.Status.ToDisplayName()}'. Ticket must be in 'Assigned' status.");
        }

        if (!TicketPermissions.CanStartProgress(ticket, userId, role))
        {
            return ServiceResult.Forbidden("Only the assigned technician or an administrator can start progress on this ticket.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var prev = ticket.Status.ToDisplayName();
            ticket.Status = TicketStatus.InProgress;
            ticket.UpdatedAt = DateTime.UtcNow;

            _historyService.CreateEntry(
                ticketId: ticket.Id,
                actionType: TicketActionTypes.StatusChanged,
                changedById: userId,
                previousValue: prev,
                newValue: TicketStatus.InProgress.ToDisplayName(),
                notes: string.IsNullOrWhiteSpace(notes) ? "Technician began investigating the issue." : notes);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success($"Ticket #{ticket.FormattedId} is now In Progress.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ServiceResult> CloseTicketAsync(int ticketId, string userId, string role, string? notes = null)
    {
        var ticket = await _context.ActiveTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found.");
        }

        if (ticket.Status != TicketStatus.Resolved)
        {
            return ServiceResult.Failure($"Only resolved tickets can be closed. Current status is '{ticket.Status.ToDisplayName()}'.");
        }

        if (!TicketPermissions.CanCloseTicket(ticket, userId, role))
        {
            return ServiceResult.Forbidden("Only the ticket creator or an administrator can close this ticket.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.UtcNow;
            var prev = ticket.Status.ToDisplayName();
            ticket.Status = TicketStatus.Closed;
            ticket.ClosedAt = now;
            ticket.UpdatedAt = now;

            _historyService.CreateEntry(
                ticketId: ticket.Id,
                actionType: TicketActionTypes.Closed,
                changedById: userId,
                previousValue: prev,
                newValue: TicketStatus.Closed.ToDisplayName(),
                notes: string.IsNullOrWhiteSpace(notes) ? "Resolution confirmed and ticket closed." : notes);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success($"Ticket #{ticket.FormattedId} has been closed.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ServiceResult> ReopenTicketAsync(int ticketId, string reason, string userId, string role)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return ServiceResult.Failure("A reason is required when reopening a ticket.");
        }

        var ticket = await _context.ActiveTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found.");
        }

        if (ticket.Status != TicketStatus.Resolved && ticket.Status != TicketStatus.Closed)
        {
            return ServiceResult.Failure($"Cannot reopen a ticket with status '{ticket.Status.ToDisplayName()}'. Only Resolved or Closed tickets can be reopened.");
        }

        if (!TicketPermissions.CanReopenTicket(ticket, userId, role))
        {
            return ServiceResult.Forbidden("Only the ticket creator or an administrator can reopen this ticket.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var prev = ticket.Status.ToDisplayName();
            ticket.Status = TicketStatus.Reopened;
            ticket.ClosedAt = null;
            ticket.UpdatedAt = DateTime.UtcNow;

            _historyService.CreateEntry(
                ticketId: ticket.Id,
                actionType: TicketActionTypes.Reopened,
                changedById: userId,
                previousValue: prev,
                newValue: TicketStatus.Reopened.ToDisplayName(),
                notes: reason.Trim());

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success($"Ticket #{ticket.FormattedId} has been reopened for further investigation.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ServiceResult> ChangeStatusAsync(int ticketId, TicketStatus newStatus, string userId, string role, string? notes = null)
    {
        if (!Enum.IsDefined(newStatus))
        {
            return ServiceResult.Failure("Invalid ticket status specified.");
        }

        var ticket = await _context.ActiveTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found.");
        }

        if (!TicketPermissions.IsValidTransition(ticket.Status, newStatus))
        {
            return ServiceResult.Failure($"Invalid status transition from '{ticket.Status.ToDisplayName()}' to '{newStatus.ToDisplayName()}'.");
        }

        var allowed = TicketPermissions.GetAllowedNextStatuses(ticket, userId, role);
        if (!allowed.Contains(newStatus))
        {
            return ServiceResult.Forbidden("You are not authorized to perform this status change.");
        }

        if (newStatus == TicketStatus.InProgress)
        {
            return await StartProgressAsync(ticketId, userId, role, notes);
        }

        if (newStatus == TicketStatus.Closed)
        {
            return await CloseTicketAsync(ticketId, userId, role, notes);
        }

        if (newStatus == TicketStatus.Reopened)
        {
            return await ReopenTicketAsync(ticketId, notes ?? string.Empty, userId, role);
        }

        if (newStatus == TicketStatus.Resolved)
        {
            if (string.IsNullOrWhiteSpace(notes))
            {
                return ServiceResult.Failure("Resolution notes are required before changing a ticket to Resolved.");
            }

            await using var resolveTx = await _context.Database.BeginTransactionAsync();
            try
            {
                var now = DateTime.UtcNow;
                var prev = ticket.Status.ToDisplayName();
                ticket.Status = TicketStatus.Resolved;
                ticket.ResolvedAt = now;
                ticket.UpdatedAt = now;

                _context.TicketResolutions.Add(new TicketResolution
                {
                    TicketId = ticket.Id,
                    ResolutionSummary = notes.Trim().Length > 120 ? notes.Trim()[..120] : notes.Trim(),
                    ResolutionNotes = notes.Trim(),
                    ResolvedById = userId,
                    ResolvedAt = now
                });

                _historyService.CreateEntry(
                    ticketId: ticket.Id,
                    actionType: TicketActionTypes.Resolved,
                    changedById: userId,
                    previousValue: prev,
                    newValue: TicketStatus.Resolved.ToDisplayName(),
                    notes: notes.Trim());

                await _context.SaveChangesAsync();
                await resolveTx.CommitAsync();

                return ServiceResult.Success($"Ticket #{ticket.FormattedId} has been resolved.");
            }
            catch
            {
                await resolveTx.RollbackAsync();
                throw;
            }
        }

        // Reopened -> Assigned (when already has active AssignedToId)
        if (newStatus == TicketStatus.Assigned)
        {
            if (string.IsNullOrEmpty(ticket.AssignedToId))
            {
                return ServiceResult.Failure("Please select an active technician to assign this ticket.");
            }

            await using var assignTx = await _context.Database.BeginTransactionAsync();
            try
            {
                var now = DateTime.UtcNow;
                var prev = ticket.Status.ToDisplayName();
                ticket.Status = TicketStatus.Assigned;
                ticket.AssignedAt = now;
                ticket.UpdatedAt = now;

                _historyService.CreateEntry(
                    ticketId: ticket.Id,
                    actionType: TicketActionTypes.StatusChanged,
                    changedById: userId,
                    previousValue: prev,
                    newValue: TicketStatus.Assigned.ToDisplayName(),
                    notes: string.IsNullOrWhiteSpace(notes) ? "Ticket returned to Assigned queue." : notes);

                await _context.SaveChangesAsync();
                await assignTx.CommitAsync();

                return ServiceResult.Success($"Ticket #{ticket.FormattedId} status updated to Assigned.");
            }
            catch
            {
                await assignTx.RollbackAsync();
                throw;
            }
        }

        return ServiceResult.Failure("Unsupported status transition.");
    }
}

