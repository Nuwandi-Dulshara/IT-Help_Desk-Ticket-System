using ITHelpDesk.Authorization;
using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface ITicketService
{
    Task<TicketIndexViewModel> GetAllTicketsAsync(TicketFilterViewModel filter, int pageSize = 10);
    Task<TicketIndexViewModel> GetMyTicketsAsync(string userId, TicketFilterViewModel filter, int pageSize = 10);
    Task<ServiceResult<TicketDetailsViewModel>> GetTicketDetailsAsync(int ticketId, string userId, string role);
    Task<ServiceResult<EditTicketViewModel>> GetTicketForEditAsync(int ticketId, string userId, string role);
    Task<ServiceResult<Ticket>> CreateTicketAsync(CreateTicketViewModel model, string userId);
    Task<ServiceResult> UpdateTicketAsync(EditTicketViewModel model, string userId, string role);
    Task<ServiceResult> SoftDeleteTicketAsync(int ticketId, string adminUserId);
}

public class TicketService : ITicketService
{
    private readonly ApplicationDbContext _context;
    private readonly IHistoryService _historyService;
    private readonly UserManager<ApplicationUser> _userManager;

    public TicketService(
        ApplicationDbContext context,
        IHistoryService historyService,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _historyService = historyService;
        _userManager = userManager;
    }

    public async Task<TicketIndexViewModel> GetAllTicketsAsync(TicketFilterViewModel filter, int pageSize = 10)
    {
        var query = _context.ActiveTickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .AsQueryable();

        query = ApplyFiltersAndSorting(query, filter);

        var page = Math.Max(1, filter.Page);
        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var technicians = await _userManager.GetUsersInRoleAsync(AppRoles.Technician);

        return new TicketIndexViewModel
        {
            Filter = filter,
            IsAllTickets = true,
            Categories = categories,
            Technicians = technicians.OrderBy(t => t.FullName).ToList(),
            Tickets = new PagedResult<Ticket>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<TicketIndexViewModel> GetMyTicketsAsync(string userId, TicketFilterViewModel filter, int pageSize = 10)
    {
        var query = _context.ActiveTickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .Where(t => t.CreatedById == userId);

        query = ApplyFiltersAndSorting(query, filter);

        var page = Math.Max(1, filter.Page);
        var totalCount = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        return new TicketIndexViewModel
        {
            Filter = filter,
            IsAllTickets = false,
            Categories = categories,
            Tickets = new PagedResult<Ticket>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ServiceResult<TicketDetailsViewModel>> GetTicketDetailsAsync(int ticketId, string userId, string role)
    {
        var ticket = await _context.ActiveTickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket is null)
        {
            return ServiceResult<TicketDetailsViewModel>.NotFound("Ticket not found.");
        }

        if (!TicketPermissions.CanViewTicket(ticket, userId, role))
        {
            return ServiceResult<TicketDetailsViewModel>.Forbidden("You are not authorized to view this ticket.");
        }

        var timeline = await _historyService.GetTicketTimelineAsync(ticketId);
        var resolutions = await _context.TicketResolutions
            .AsNoTracking()
            .Include(r => r.ResolvedBy)
            .Where(r => r.TicketId == ticketId)
            .OrderByDescending(r => r.ResolvedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync();

        var vm = new TicketDetailsViewModel
        {
            Ticket = ticket,
            Timeline = timeline,
            Resolutions = resolutions,
            CanEdit = TicketPermissions.CanEditTicket(ticket, userId, role),
            CanAssign = role == AppRoles.Admin && ticket.Status != TicketStatus.Closed,
            CanChangePriority = role == AppRoles.Admin,
            CanStartProgress = TicketPermissions.CanStartProgress(ticket, userId, role),
            CanResolve = TicketPermissions.CanResolveTicket(ticket, userId, role),
            CanClose = TicketPermissions.CanCloseTicket(ticket, userId, role),
            CanReopen = TicketPermissions.CanReopenTicket(ticket, userId, role),
            CanDelete = role == AppRoles.Admin,
            AllowedNextStatuses = TicketPermissions.GetAllowedNextStatuses(ticket, userId, role)
        };

        return ServiceResult<TicketDetailsViewModel>.Success(vm);
    }

    public async Task<ServiceResult<EditTicketViewModel>> GetTicketForEditAsync(int ticketId, string userId, string role)
    {
        var ticket = await _context.ActiveTickets
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket is null)
        {
            return ServiceResult<EditTicketViewModel>.NotFound("Ticket not found.");
        }

        if (!TicketPermissions.CanEditTicket(ticket, userId, role))
        {
            return ServiceResult<EditTicketViewModel>.Forbidden("You can only edit permitted information on open tickets you own.");
        }

        var categories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        return ServiceResult<EditTicketViewModel>.Success(new EditTicketViewModel
        {
            Id = ticket.Id,
            Subject = ticket.Subject,
            Description = ticket.Description,
            CategoryId = ticket.CategoryId,
            Priority = ticket.Priority,
            Categories = categories
        });
    }

    public async Task<ServiceResult<Ticket>> CreateTicketAsync(CreateTicketViewModel model, string userId)
    {
        var category = await _context.TicketCategories.FindAsync(model.CategoryId);
        if (category is null)
        {
            return ServiceResult<Ticket>.Failure("Selected ticket category does not exist.");
        }

        if (!Enum.IsDefined(model.Priority))
        {
            return ServiceResult<Ticket>.Failure("Invalid ticket priority selected.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.UtcNow;
            var ticket = new Ticket
            {
                Subject = model.Subject.Trim(),
                Description = model.Description.Trim(),
                CategoryId = model.CategoryId,
                CreatedById = userId,
                Priority = model.Priority,
                Status = TicketStatus.Open,
                CreatedAt = now
            };

            _context.Tickets.Add(ticket);
            await _context.SaveChangesAsync();

            _historyService.CreateEntry(
                ticketId: ticket.Id,
                actionType: TicketActionTypes.Created,
                changedById: userId,
                previousValue: null,
                newValue: TicketStatus.Open.ToDisplayName(),
                notes: $"Ticket #{ticket.FormattedId} created in '{category.Name}' with {ticket.Priority} priority.");

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult<Ticket>.Success(ticket, $"Support ticket #{ticket.FormattedId} has been created.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ServiceResult> UpdateTicketAsync(EditTicketViewModel model, string userId, string role)
    {
        var ticket = await _context.ActiveTickets
            .Include(t => t.Category)
            .FirstOrDefaultAsync(t => t.Id == model.Id);

        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found.");
        }

        if (!TicketPermissions.CanEditTicket(ticket, userId, role))
        {
            return ServiceResult.Forbidden("You are not permitted to edit this ticket in its current state.");
        }

        var newCategory = await _context.TicketCategories.FindAsync(model.CategoryId);
        if (newCategory is null)
        {
            return ServiceResult.Failure("Selected ticket category does not exist.");
        }

        if (!Enum.IsDefined(model.Priority))
        {
            return ServiceResult.Failure("Invalid ticket priority selected.");
        }

        var changes = new List<string>();
        var trimmedSubject = model.Subject.Trim();
        var trimmedDesc = model.Description.Trim();
        var oldPriority = ticket.Priority;

        if (!string.Equals(ticket.Subject, trimmedSubject, StringComparison.Ordinal))
        {
            changes.Add($"Subject updated to '{trimmedSubject}'");
            ticket.Subject = trimmedSubject;
        }

        if (!string.Equals(ticket.Description, trimmedDesc, StringComparison.Ordinal))
        {
            changes.Add("Description updated");
            ticket.Description = trimmedDesc;
        }

        if (ticket.CategoryId != model.CategoryId)
        {
            changes.Add($"Category changed from '{ticket.Category?.Name}' to '{newCategory.Name}'");
            ticket.CategoryId = model.CategoryId;
        }

        bool priorityChanged = ticket.Priority != model.Priority;
        if (priorityChanged)
        {
            ticket.Priority = model.Priority;
        }

        if (changes.Count == 0 && !priorityChanged)
        {
            return ServiceResult.Success("No changes were detected.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            ticket.UpdatedAt = DateTime.UtcNow;

            if (changes.Count > 0)
            {
                _historyService.CreateEntry(
                    ticketId: ticket.Id,
                    actionType: TicketActionTypes.Updated,
                    changedById: userId,
                    previousValue: null,
                    newValue: "Updated",
                    notes: string.Join("; ", changes));
            }

            if (priorityChanged)
            {
                _historyService.CreateEntry(
                    ticketId: ticket.Id,
                    actionType: TicketActionTypes.PriorityChanged,
                    changedById: userId,
                    previousValue: oldPriority.ToString(),
                    newValue: model.Priority.ToString(),
                    notes: "Priority updated during ticket edit.");
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success($"Ticket #{ticket.FormattedId} has been updated.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<ServiceResult> SoftDeleteTicketAsync(int ticketId, string adminUserId)
    {
        var ticket = await _context.ActiveTickets.FirstOrDefaultAsync(t => t.Id == ticketId);
        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found or already deleted.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.UtcNow;
            ticket.IsDeleted = true;
            ticket.DeletedAt = now;
            ticket.UpdatedAt = now;

            _historyService.CreateEntry(
                ticketId: ticket.Id,
                actionType: TicketActionTypes.Deleted,
                changedById: adminUserId,
                previousValue: ticket.Status.ToDisplayName(),
                newValue: "Soft Deleted",
                notes: $"Ticket #{ticket.FormattedId} soft-deleted by administrator.");

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success($"Ticket #{ticket.FormattedId} has been deleted.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static IQueryable<Ticket> ApplyFiltersAndSorting(IQueryable<Ticket> query, TicketFilterViewModel filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var raw = filter.Search.Trim();
            var term = raw.ToLower();
            int? parsedId = int.TryParse(raw.TrimStart('#', '0'), out var idVal) ? idVal : (raw == "000" ? 0 : null);

            query = query.Where(t =>
                t.Subject.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term) ||
                (t.CreatedBy != null && t.CreatedBy.FullName.ToLower().Contains(term)) ||
                (parsedId.HasValue && t.Id == parsedId.Value));
        }

        if (filter.CategoryId.HasValue && filter.CategoryId.Value > 0)
        {
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(t => t.Priority == filter.Priority.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(t => t.Status == filter.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.TechnicianId))
        {
            if (filter.TechnicianId == "unassigned")
            {
                query = query.Where(t => t.AssignedToId == null);
            }
            else
            {
                query = query.Where(t => t.AssignedToId == filter.TechnicianId);
            }
        }

        if (filter.CreatedDate.HasValue)
        {
            var start = filter.CreatedDate.Value.Date;
            var end = start.AddDays(1);
            query = query.Where(t => t.CreatedAt >= start && t.CreatedAt < end);
        }

        query = filter.SortBy switch
        {
            "oldest" => query.OrderBy(t => t.CreatedAt).ThenBy(t => t.Id),
            "priority_desc" => query.OrderByDescending(t => t.Priority).ThenByDescending(t => t.CreatedAt),
            "priority_asc" => query.OrderBy(t => t.Priority).ThenByDescending(t => t.CreatedAt),
            "status" => query.OrderBy(t => t.Status).ThenByDescending(t => t.CreatedAt),
            "updated" => query.OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt),
            _ => query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
        };

        return query;
    }
}

