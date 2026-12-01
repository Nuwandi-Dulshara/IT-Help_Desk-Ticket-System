namespace ITHelpDesk.ViewModels;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalCount { get; init; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
    public int StartItem => TotalCount == 0 ? 0 : ((PageNumber - 1) * PageSize) + 1;
    public int EndItem => Math.Min(PageNumber * PageSize, TotalCount);
}

public class PaginationViewModel
{
    public int PageNumber { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public int TotalCount { get; init; }
    public int StartItem { get; init; }
    public int EndItem { get; init; }
    public string ActionName { get; init; } = "Index";
    public string? ControllerName { get; init; }
    public Dictionary<string, string?> RouteValues { get; init; } = new();
}

public class EmptyStateViewModel
{
    public string Icon { get; init; } = "bi-inbox";
    public string Title { get; init; } = "No records found";
    public string Description { get; init; } = "There are no items matching your current criteria.";
    public string? ActionText { get; init; }
    public string? ActionUrl { get; init; }
}

public record BreadcrumbItem(string Label, string? Url = null, bool IsActive = false);

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

