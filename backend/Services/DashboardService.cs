using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync(string userId, string role);
}

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<DashboardViewModel> GetDashboardAsync(string userId, string role)
    {
        var currentUser = await _userManager.FindByIdAsync(userId);
        bool isAdmin = role == AppRoles.Admin;
        bool isTechnician = role == AppRoles.Technician;

        // Scope non-deleted tickets strictly by user role
        var scopedQuery = _context.ActiveTickets.AsNoTracking();
        if (isTechnician)
        {
            scopedQuery = scopedQuery.Where(t => t.AssignedToId == userId || t.CreatedById == userId);
        }
        else if (!isAdmin)
        {
            scopedQuery = scopedQuery.Where(t => t.CreatedById == userId);
        }

        var tickets = await scopedQuery
            .Include(t => t.Category)
            .Include(t => t.AssignedTo)
            .Include(t => t.CreatedBy)
            .ToListAsync();

        int total = tickets.Count;
        int open = tickets.Count(t => t.Status == TicketStatus.Open);
        int assigned = tickets.Count(t => t.Status == TicketStatus.Assigned);
        int inProgress = tickets.Count(t => t.Status == TicketStatus.InProgress);
        int resolved = tickets.Count(t => t.Status == TicketStatus.Resolved);
        int closed = tickets.Count(t => t.Status == TicketStatus.Closed);
        int reopened = tickets.Count(t => t.Status == TicketStatus.Reopened);
        int high = tickets.Count(t => t.Priority == TicketPriority.High);
        int critical = tickets.Count(t => t.Priority == TicketPriority.Critical);
        int low = tickets.Count(t => t.Priority == TicketPriority.Low);
        int medium = tickets.Count(t => t.Priority == TicketPriority.Medium);

        // Weekly Activity (Last 7 Days UTC)
        var today = DateTime.UtcNow.Date;
        var startDay = today.AddDays(-6);
        var scopedTicketIds = tickets.Select(t => t.Id).ToHashSet();

        var recentResolutions = await _context.TicketResolutions
            .AsNoTracking()
            .Where(r => r.ResolvedAt >= startDay && scopedTicketIds.Contains(r.TicketId))
            .ToListAsync();

        var weeklyLabels = new string[7];
        var weeklyCreated = new int[7];
        var weeklyResolved = new int[7];

        for (int i = 0; i < 7; i++)
        {
            var day = startDay.AddDays(i);
            var nextDay = day.AddDays(1);
            weeklyLabels[i] = day.ToString("ddd dd");
            weeklyCreated[i] = tickets.Count(t => t.CreatedAt >= day && t.CreatedAt < nextDay);
            weeklyResolved[i] = recentResolutions.Count(r => r.ResolvedAt >= day && r.ResolvedAt < nextDay);
        }

        // Tickets by Category
        var allCategories = await _context.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var categoryLabels = allCategories.Select(c => c.Name).ToArray();
        var categoryCounts = allCategories.Select(c => tickets.Count(t => t.CategoryId == c.Id)).ToArray();

        // Technician Workload (Admin Only)
        string[]? techNames = null;
        int[]? techActive = null;
        int[]? techResolved = null;

        if (isAdmin)
        {
            var techUsers = (await _userManager.GetUsersInRoleAsync(AppRoles.Technician))
                .Where(u => u.IsActive)
                .OrderBy(u => u.FullName)
                .ToList();

            techNames = techUsers.Select(u => u.FullName).ToArray();
            techActive = techUsers.Select(u => tickets.Count(t =>
                t.AssignedToId == u.Id &&
                (t.Status == TicketStatus.Assigned || t.Status == TicketStatus.InProgress || t.Status == TicketStatus.Reopened))).ToArray();
            techResolved = techUsers.Select(u => tickets.Count(t =>
                t.AssignedToId == u.Id &&
                (t.Status == TicketStatus.Resolved || t.Status == TicketStatus.Closed))).ToArray();
        }

        var recentTickets = tickets
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Take(8)
            .ToList();

        // Recent Activity Timeline (scoped to visible non-deleted tickets)
        var historyQuery = _context.TicketHistories
            .AsNoTracking()
            .Include(h => h.ChangedBy)
            .Include(h => h.Ticket)
            .Where(h => h.Ticket != null && !h.Ticket.IsDeleted);

        if (isTechnician)
        {
            historyQuery = historyQuery.Where(h => h.Ticket!.AssignedToId == userId || h.Ticket.CreatedById == userId);
        }
        else if (!isAdmin)
        {
            historyQuery = historyQuery.Where(h => h.Ticket!.CreatedById == userId);
        }

        var recentActivity = await historyQuery
            .OrderByDescending(h => h.CreatedAt)
            .ThenByDescending(h => h.Id)
            .Take(8)
            .ToListAsync();

        return new DashboardViewModel
        {
            UserFullName = currentUser?.FullName ?? "User",
            Role = role,
            IsAdmin = isAdmin,
            IsTechnician = isTechnician,
            TotalTickets = total,
            OpenTickets = open,
            AssignedTickets = assigned,
            InProgressTickets = inProgress,
            ResolvedTickets = resolved,
            ClosedTickets = closed,
            ReopenedTickets = reopened,
            HighPriorityTickets = high,
            CriticalTickets = critical,
            RecentTickets = recentTickets,
            RecentActivity = recentActivity,
            Charts = new DashboardChartData
            {
                StatusLabels = ["Open", "Assigned", "In Progress", "Resolved", "Closed", "Reopened"],
                StatusCounts = [open, assigned, inProgress, resolved, closed, reopened],
                PriorityLabels = ["Low", "Medium", "High", "Critical"],
                PriorityCounts = [low, medium, high, critical],
                WeeklyLabels = weeklyLabels,
                WeeklyCreated = weeklyCreated,
                WeeklyResolved = weeklyResolved,
                CategoryLabels = categoryLabels,
                CategoryCounts = categoryCounts,
                TechnicianNames = techNames,
                TechnicianActiveCounts = techActive,
                TechnicianResolvedCounts = techResolved
            }
        };
    }
}

