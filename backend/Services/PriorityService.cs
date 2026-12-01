using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface IPriorityService
{
    Task<PriorityIndexViewModel> GetPriorityOverviewAsync(
        string? search,
        TicketPriority? priority,
        TicketStatus? status,
        int? categoryId,
        string sortBy = "priority_desc",
        int page = 1,
        int pageSize = 10);

    Task<ServiceResult> UpdatePriorityAsync(int ticketId, TicketPriority newPriority, string? notes, string adminUserId, string callerRole);
}

public class PriorityService : IPriorityService
{
    private readonly ApplicationDbContext _context;
    private readonly IHistoryService _historyService;

    public PriorityService(ApplicationDbContext context, IHistoryService historyService)
    {
        _context = context;
        _historyService = historyService;
    }

    public async Task<PriorityIndexViewModel> GetPriorityOverviewAsync(
        string? search,
        TicketPriority? priority,
        TicketStatus? status,
        int? categoryId,
        string sortBy = "priority_desc",
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);
        var activeQuery = _context.ActiveTickets.AsNoTracking();

        var lowCount = await activeQuery.CountAsync(t => t.Priority == TicketPriority.Low);
        var mediumCount = await activeQuery.CountAsync(t => t.Priority == TicketPriority.Medium);
        var highCount = await activeQuery.CountAsync(t => t.Priority == TicketPriority.High);
        var criticalCount = await activeQuery.CountAsync(t => t.Priority == TicketPriority.Critical);

        var query = activeQuery
            .Include(t => t.Category)
            .Include(t => t.AssignedTo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var raw = search.Trim();
            var term = raw.ToLower();
            int? parsedId = int.TryParse(raw.TrimStart('#', '0'), out var idVal) ? idVal : null;
            query = query.Where(t =>
                t.Subject.ToLower().Contains(term) ||
                (parsedId.HasValue && t.Id == parsedId.Value));
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }

        query = sortBy switch
        {
            "priority_asc" => query.OrderBy(t => t.Priority).ThenByDescending(t => t.CreatedAt),
            "newest" => query.OrderByDescending(t => t.CreatedAt),
            "oldest" => query.OrderBy(t => t.CreatedAt),
            _ => query.OrderByDescending(t => t.Priority).ThenByDescending(t => t.CreatedAt)
        };

        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        return new PriorityIndexViewModel
        {
            LowCount = lowCount,
            MediumCount = mediumCount,
            HighCount = highCount,
            CriticalCount = criticalCount,
            Categories = categories,
            Search = search,
            Priority = priority,
            Status = status,
            CategoryId = categoryId,
            SortBy = sortBy,
            Tickets = new PagedResult<Ticket>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ServiceResult> UpdatePriorityAsync(
        int ticketId,
        TicketPriority newPriority,
        string? notes,
        string adminUserId,
        string callerRole)
    {
        if (callerRole != AppRoles.Admin)
        {
            return ServiceResult.Forbidden("Only administrators can manage ticket priorities.");
        }

        if (!Enum.IsDefined(newPriority))
        {
            return ServiceResult.Failure("Invalid ticket priority level.");
        }

        var ticket = await _context.ActiveTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found.");
        }

        if (ticket.Priority == newPriority)
        {
            return ServiceResult.Success($"Ticket #{ticket.FormattedId} is already set to {newPriority} priority.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var previousPriority = ticket.Priority;
            ticket.Priority = newPriority;
            ticket.UpdatedAt = DateTime.UtcNow;

            _historyService.CreateEntry(
                ticketId: ticket.Id,
                actionType: TicketActionTypes.PriorityChanged,
                changedById: adminUserId,
                previousValue: previousPriority.ToString(),
                newValue: newPriority.ToString(),
                notes: string.IsNullOrWhiteSpace(notes)
                    ? $"Priority changed from {previousPriority} to {newPriority}."
                    : notes.Trim());

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success($"Ticket #{ticket.FormattedId} priority updated from {previousPriority} to {newPriority}.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

