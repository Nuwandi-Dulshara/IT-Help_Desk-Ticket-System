using ITHelpDesk.Models;

namespace ITHelpDesk.ViewModels;

public class DashboardChartData
{
    public string[] StatusLabels { get; init; } = [];
    public int[] StatusCounts { get; init; } = [];

    public string[] PriorityLabels { get; init; } = [];
    public int[] PriorityCounts { get; init; } = [];

    public string[] WeeklyLabels { get; init; } = [];
    public int[] WeeklyCreated { get; init; } = [];
    public int[] WeeklyResolved { get; init; } = [];

    public string[] CategoryLabels { get; init; } = [];
    public int[] CategoryCounts { get; init; } = [];

    public string[]? TechnicianNames { get; init; }
    public int[]? TechnicianActiveCounts { get; init; }
    public int[]? TechnicianResolvedCounts { get; init; }
}

public class DashboardViewModel
{
    public string UserFullName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsAdmin { get; init; }
    public bool IsTechnician { get; init; }

    // 9 Required Summary Cards
    public int TotalTickets { get; init; }
    public int OpenTickets { get; init; }
    public int AssignedTickets { get; init; }
    public int InProgressTickets { get; init; }
    public int ResolvedTickets { get; init; }
    public int ClosedTickets { get; init; }
    public int ReopenedTickets { get; init; }
    public int HighPriorityTickets { get; init; }
    public int CriticalTickets { get; init; }

    public DashboardChartData Charts { get; init; } = new();
    public IReadOnlyList<Ticket> RecentTickets { get; init; } = [];
    public IReadOnlyList<TicketHistory> RecentActivity { get; init; } = [];
}

