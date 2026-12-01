using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface IAssignmentService
{
    Task<AssignmentIndexViewModel> GetAssignmentsOverviewAsync(
        string? search,
        string? assignmentState,
        int? categoryId,
        TicketPriority? priority,
        TicketStatus? status,
        int page = 1,
        int pageSize = 10);

    Task<AssignedTicketsViewModel> GetTechnicianAssignedTicketsAsync(
        string technicianId,
        string? search,
        int? categoryId,
        TicketPriority? priority,
        TicketStatus? status,
        int page = 1,
        int pageSize = 10);

    Task<IReadOnlyList<ApplicationUser>> GetActiveTechniciansAsync();
    Task<ServiceResult<AssignTicketViewModel>> GetAssignFormAsync(int ticketId);
    Task<ServiceResult> AssignOrReassignAsync(int ticketId, string technicianId, string? notes, string adminUserId, string callerRole);
}

public class AssignmentService : IAssignmentService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IHistoryService _historyService;

    public AssignmentService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IHistoryService historyService)
    {
        _context = context;
        _userManager = userManager;
        _historyService = historyService;
    }

    public async Task<IReadOnlyList<ApplicationUser>> GetActiveTechniciansAsync()
    {
        var technicians = await _userManager.GetUsersInRoleAsync(AppRoles.Technician);
        return technicians
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .ToList();
    }

    public async Task<AssignmentIndexViewModel> GetAssignmentsOverviewAsync(
        string? search,
        string? assignmentState,
        int? categoryId,
        TicketPriority? priority,
        TicketStatus? status,
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);
        var activeQuery = _context.ActiveTickets.AsNoTracking();

        var unassignedCount = await activeQuery.CountAsync(t => t.AssignedToId == null);
        var assignedCount = await activeQuery.CountAsync(t => t.AssignedToId != null);
        var inProgressCount = await activeQuery.CountAsync(t => t.Status == TicketStatus.InProgress);
        var activeTechnicians = await GetActiveTechniciansAsync();

        var query = activeQuery
            .Include(t => t.Category)
            .Include(t => t.AssignedTo)
            .Include(t => t.CreatedBy)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var raw = search.Trim();
            var term = raw.ToLower();
            int? parsedId = int.TryParse(raw.TrimStart('#', '0'), out var idVal) ? idVal : null;
            query = query.Where(t =>
                t.Subject.ToLower().Contains(term) ||
                (t.AssignedTo != null && t.AssignedTo.FullName.ToLower().Contains(term)) ||
                (parsedId.HasValue && t.Id == parsedId.Value));
        }

        if (assignmentState == "unassigned")
        {
            query = query.Where(t => t.AssignedToId == null);
        }
        else if (assignmentState == "assigned")
        {
            query = query.Where(t => t.AssignedToId != null);
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(t => t.AssignedToId != null)
            .ThenByDescending(t => t.Priority)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        return new AssignmentIndexViewModel
        {
            UnassignedCount = unassignedCount,
            AssignedCount = assignedCount,
            ActiveTechniciansCount = activeTechnicians.Count,
            InProgressCount = inProgressCount,
            Categories = categories,
            ActiveTechnicians = activeTechnicians,
            Search = search,
            AssignmentState = assignmentState,
            CategoryId = categoryId,
            Priority = priority,
            Status = status,
            Tickets = new PagedResult<Ticket>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<AssignedTicketsViewModel> GetTechnicianAssignedTicketsAsync(
        string technicianId,
        string? search,
        int? categoryId,
        TicketPriority? priority,
        TicketStatus? status,
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);
        var query = _context.ActiveTickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .Where(t => t.AssignedToId == technicianId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var raw = search.Trim();
            var term = raw.ToLower();
            int? parsedId = int.TryParse(raw.TrimStart('#', '0'), out var idVal) ? idVal : null;
            query = query.Where(t =>
                t.Subject.ToLower().Contains(term) ||
                t.Description.ToLower().Contains(term) ||
                (parsedId.HasValue && t.Id == parsedId.Value));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(t => t.Priority == priority.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(t => t.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(t => t.Priority)
            .ThenByDescending(t => t.AssignedAt ?? t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        return new AssignedTicketsViewModel
        {
            Categories = categories,
            Search = search,
            CategoryId = categoryId,
            Priority = priority,
            Status = status,
            Tickets = new PagedResult<Ticket>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<ServiceResult<AssignTicketViewModel>> GetAssignFormAsync(int ticketId)
    {
        var ticket = await _context.ActiveTickets
            .AsNoTracking()
            .Include(t => t.Category)
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket is null)
        {
            return ServiceResult<AssignTicketViewModel>.NotFound("Ticket not found.");
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return ServiceResult<AssignTicketViewModel>.Failure("Closed tickets cannot be assigned or reassigned unless reopened first.");
        }

        var activeTechnicians = await GetActiveTechniciansAsync();

        return ServiceResult<AssignTicketViewModel>.Success(new AssignTicketViewModel
        {
            TicketId = ticket.Id,
            Ticket = ticket,
            TechnicianId = ticket.AssignedToId ?? string.Empty,
            ActiveTechnicians = activeTechnicians
        });
    }

    public async Task<ServiceResult> AssignOrReassignAsync(
        int ticketId,
        string technicianId,
        string? notes,
        string adminUserId,
        string callerRole)
    {
        if (callerRole != AppRoles.Admin)
        {
            return ServiceResult.Forbidden("Only administrators can assign or reassign tickets.");
        }

        var ticket = await _context.ActiveTickets
            .Include(t => t.AssignedTo)
            .FirstOrDefaultAsync(t => t.Id == ticketId);

        if (ticket is null)
        {
            return ServiceResult.NotFound("Ticket not found.");
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return ServiceResult.Failure("Closed tickets cannot be assigned or reassigned unless reopened.");
        }

        if (string.IsNullOrWhiteSpace(technicianId))
        {
            return ServiceResult.Failure("Please select an active technician.");
        }

        var newTech = await _userManager.FindByIdAsync(technicianId);
        if (newTech is null)
        {
            return ServiceResult.Failure("Selected technician was not found.");
        }

        if (!newTech.IsActive)
        {
            return ServiceResult.Failure("Inactive technicians cannot be assigned to tickets.");
        }

        if (!await _userManager.IsInRoleAsync(newTech, AppRoles.Technician))
        {
            return ServiceResult.Failure("Selected user does not hold the Technician role.");
        }

        bool isInitialAssignment = string.IsNullOrEmpty(ticket.AssignedToId);
        var previousTechName = ticket.AssignedTo?.FullName;

        if (!isInitialAssignment && ticket.AssignedToId == newTech.Id && ticket.Status != TicketStatus.Reopened)
        {
            return ServiceResult.Failure("This ticket is already assigned to the selected technician. Please choose a different technician to reassign.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var now = DateTime.UtcNow;
            var prevStatus = ticket.Status;

            ticket.AssignedToId = newTech.Id;
            ticket.AssignedAt = now;
            ticket.UpdatedAt = now;

            if (ticket.Status == TicketStatus.Open || ticket.Status == TicketStatus.Reopened)
            {
                ticket.Status = TicketStatus.Assigned;
            }

            if (isInitialAssignment)
            {
                _historyService.CreateEntry(
                    ticketId: ticket.Id,
                    actionType: TicketActionTypes.Assigned,
                    changedById: adminUserId,
                    previousValue: "Unassigned",
                    newValue: newTech.FullName,
                    notes: string.IsNullOrWhiteSpace(notes)
                        ? $"Assigned to {newTech.FullName}. Status changed from {prevStatus.ToDisplayName()} to {ticket.Status.ToDisplayName()}."
                        : notes.Trim());
            }
            else
            {
                _historyService.CreateEntry(
                    ticketId: ticket.Id,
                    actionType: TicketActionTypes.Reassigned,
                    changedById: adminUserId,
                    previousValue: previousTechName ?? "Previous Technician",
                    newValue: newTech.FullName,
                    notes: string.IsNullOrWhiteSpace(notes)
                        ? $"Reassigned from {previousTechName} to {newTech.FullName}."
                        : notes.Trim());
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success(
                isInitialAssignment
                    ? $"Ticket #{ticket.FormattedId} has been assigned to {newTech.FullName}."
                    : $"Ticket #{ticket.FormattedId} has been reassigned to {newTech.FullName}.");
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

