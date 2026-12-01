using ITHelpDesk.Authorization;
using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface IResolutionService
{
    Task<ServiceResult<ResolveTicketViewModel>> GetResolveFormAsync(int ticketId, string userId, string role);
    Task<ServiceResult<TicketResolution>> ResolveTicketAsync(ResolveTicketViewModel model, string userId, string role);
    Task<ResolutionHistoryIndexViewModel> GetResolutionHistoryAsync(ResolutionFilterViewModel filter, string userId, string role, int pageSize = 10);
    Task<ServiceResult<ResolutionDetailsViewModel>> GetResolutionDetailsAsync(int resolutionId, string userId, string role);
}

public class ResolutionService : IResolutionService
{
    private readonly ApplicationDbContext _context;
    private readonly IHistoryService _historyService;

    public ResolutionService(ApplicationDbContext context, IHistoryService historyService)
    {
        _context = context;
        _historyService = historyService;
    }

    public async Task<ServiceResult<ResolveTicketViewModel>> GetResolveFormAsync(int ticketId, string userId, string role)
    {
        var ticket = await _context.ActiveTickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket is null)
        {
            return ServiceResult<ResolveTicketViewModel>.NotFound("Ticket not found.");
        }

        if (!TicketPermissions.CanViewTicket(ticket, userId, role))
        {
            return ServiceResult<ResolveTicketViewModel>.Forbidden("You do not have access to this ticket.");
        }

        if (!TicketPermissions.CanResolveTicket(ticket, userId, role))
        {
            return ServiceResult<ResolveTicketViewModel>.Failure(
                ticket.Status != TicketStatus.InProgress
                    ? $"Ticket must be 'In Progress' before it can be resolved (current status: {ticket.Status.ToDisplayName()})."
                    : "Only the assigned technician or an administrator can resolve this ticket.");
        }

        return ServiceResult<ResolveTicketViewModel>.Success(new ResolveTicketViewModel
        {
            TicketId = ticket.Id,
            Ticket = ticket
        });
    }

    public async Task<ServiceResult<TicketResolution>> ResolveTicketAsync(ResolveTicketViewModel model, string userId, string role)
    {
        if (string.IsNullOrWhiteSpace(model.ResolutionNotes))
        {
            return ServiceResult<TicketResolution>.Failure("Resolution notes are required before resolving a ticket.");
        }

        if (string.IsNullOrWhiteSpace(model.ResolutionSummary))
        {
            return ServiceResult<TicketResolution>.Failure("Resolution summary is required.");
        }

        var ticket = await _context.ActiveTickets.FirstOrDefaultAsync(t => t.Id == model.TicketId);
        if (ticket is null)
        {
            return ServiceResult<TicketResolution>.NotFound("Ticket not found.");
        }

        if (!TicketPermissions.CanResolveTicket(ticket, userId, role))
        {
            if (role != AppRoles.Admin && ticket.AssignedToId != userId)
            {
                return ServiceResult<TicketResolution>.Forbidden("Only the assigned technician or an administrator can resolve this ticket.");
            }

            return ServiceResult<TicketResolution>.Failure(
                $"Cannot resolve ticket in status '{ticket.Status.ToDisplayName()}'. Ticket must be 'In Progress'.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.UtcNow;
            var previousStatus = ticket.Status.ToDisplayName();

            ticket.Status = TicketStatus.Resolved;
            ticket.ResolvedAt = now;
            ticket.UpdatedAt = now;

            var resolution = new TicketResolution
            {
                TicketId = ticket.Id,
                ResolutionSummary = model.ResolutionSummary.Trim(),
                ResolutionNotes = model.ResolutionNotes.Trim(),
                ResolvedById = userId,
                ResolvedAt = now
            };

            _context.TicketResolutions.Add(resolution);

            _historyService.CreateEntry(
                ticketId: ticket.Id,
                actionType: TicketActionTypes.Resolved,
                changedById: userId,
                previousValue: previousStatus,
                newValue: TicketStatus.Resolved.ToDisplayName(),
                notes: $"{resolution.ResolutionSummary} — {resolution.ResolutionNotes}");

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult<TicketResolution>.Success(resolution, $"Ticket #{ticket.FormattedId} has been marked as Resolved.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ResolutionHistoryIndexViewModel> GetResolutionHistoryAsync(
        ResolutionFilterViewModel filter,
        string userId,
        string role,
        int pageSize = 10)
    {
        var page = Math.Max(1, filter.Page);
        var todayUtc = DateTime.UtcNow.Date;
        var tomorrowUtc = todayUtc.AddDays(1);

        // Role-scoped ticket query for summary metrics
        var scopedTickets = _context.ActiveTickets.AsNoTracking();
        if (role == AppRoles.Technician)
        {
            scopedTickets = scopedTickets.Where(t => t.AssignedToId == userId || t.CreatedById == userId);
        }
        else if (role != AppRoles.Admin)
        {
            scopedTickets = scopedTickets.Where(t => t.CreatedById == userId);
        }

        var totalResolved = await scopedTickets.CountAsync(t => t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed);
        var closedCount = await scopedTickets.CountAsync(t => t.Status == TicketStatus.Closed);
        var reopenedCount = await scopedTickets.CountAsync(t => t.Status == TicketStatus.Reopened);

        // Role-scoped resolution records query
        var resQuery = _context.TicketResolutions
            .AsNoTracking()
            .Include(r => r.Ticket)
                .ThenInclude(t => t!.Category)
            .Include(r => r.ResolvedBy)
            .Where(r => r.Ticket != null && !r.Ticket.IsDeleted);

        if (role == AppRoles.Technician)
        {
            resQuery = resQuery.Where(r =>
                r.ResolvedById == userId ||
                r.Ticket!.AssignedToId == userId ||
                r.Ticket.CreatedById == userId);
        }
        else if (role != AppRoles.Admin)
        {
            resQuery = resQuery.Where(r => r.Ticket!.CreatedById == userId);
        }

        var resolvedToday = await resQuery.CountAsync(r => r.ResolvedAt >= todayUtc && r.ResolvedAt < tomorrowUtc);

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var raw = filter.Search.Trim();
            var term = raw.ToLower();
            int? parsedId = int.TryParse(raw.TrimStart('#', '0'), out var idVal) ? idVal : null;
            resQuery = resQuery.Where(r =>
                r.ResolutionSummary.ToLower().Contains(term) ||
                r.ResolutionNotes.ToLower().Contains(term) ||
                r.Ticket!.Subject.ToLower().Contains(term) ||
                (parsedId.HasValue && (r.TicketId == parsedId.Value || r.Id == parsedId.Value)));
        }

        if (filter.CategoryId.HasValue && filter.CategoryId.Value > 0)
        {
            resQuery = resQuery.Where(r => r.Ticket!.CategoryId == filter.CategoryId.Value);
        }

        if (role == AppRoles.Admin && !string.IsNullOrWhiteSpace(filter.ResolvedById))
        {
            resQuery = resQuery.Where(r => r.ResolvedById == filter.ResolvedById);
        }

        if (filter.DateFrom.HasValue)
        {
            var start = filter.DateFrom.Value.Date;
            resQuery = resQuery.Where(r => r.ResolvedAt >= start);
        }

        if (filter.DateTo.HasValue)
        {
            var end = filter.DateTo.Value.Date.AddDays(1);
            resQuery = resQuery.Where(r => r.ResolvedAt < end);
        }

        if (filter.Status.HasValue)
        {
            resQuery = resQuery.Where(r => r.Ticket!.Status == filter.Status.Value);
        }

        var totalCount = await resQuery.CountAsync();
        var items = await resQuery
            .OrderByDescending(r => r.ResolvedAt)
            .ThenByDescending(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var resolvers = role == AppRoles.Admin
            ? await _context.Users
                .AsNoTracking()
                .Where(u => u.Resolutions.Any())
                .OrderBy(u => u.FullName)
                .ToListAsync()
            : [];

        return new ResolutionHistoryIndexViewModel
        {
            TotalResolvedCount = totalResolved,
            ClosedCount = closedCount,
            ReopenedCount = reopenedCount,
            ResolvedTodayCount = resolvedToday,
            Filter = filter,
            Categories = categories,
            Resolvers = resolvers,
            ShowTechnicianFilter = role == AppRoles.Admin,
            Resolutions = new PagedResult<TicketResolution>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ServiceResult<ResolutionDetailsViewModel>> GetResolutionDetailsAsync(int resolutionId, string userId, string role)
    {
        var resolution = await _context.TicketResolutions
            .AsNoTracking()
            .Include(r => r.ResolvedBy)
            .Include(r => r.Ticket)
                .ThenInclude(t => t!.Category)
            .Include(r => r.Ticket)
                .ThenInclude(t => t!.CreatedBy)
            .Include(r => r.Ticket)
                .ThenInclude(t => t!.AssignedTo)
            .FirstOrDefaultAsync(r => r.Id == resolutionId);

        if (resolution?.Ticket is null || resolution.Ticket.IsDeleted)
        {
            return ServiceResult<ResolutionDetailsViewModel>.NotFound("Resolution record was not found.");
        }

        if (!TicketPermissions.CanViewTicket(resolution.Ticket, userId, role) && resolution.ResolvedById != userId)
        {
            return ServiceResult<ResolutionDetailsViewModel>.Forbidden("You are not authorized to view this resolution record.");
        }

        var timeline = await _historyService.GetTicketTimelineAsync(resolution.TicketId);

        return ServiceResult<ResolutionDetailsViewModel>.Success(new ResolutionDetailsViewModel
        {
            Resolution = resolution,
            Ticket = resolution.Ticket,
            Timeline = timeline
        });
    }
}

