using System.ComponentModel.DataAnnotations;
using ITHelpDesk.Models;

namespace ITHelpDesk.ViewModels;

public class CategoryListItemViewModel
{
    public int Id { get; init; }
    public string FormattedId => Id.ToString("D3");
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public int ActiveTicketCount { get; init; }
}

public class CategoryIndexViewModel
{
    public PagedResult<CategoryListItemViewModel> Categories { get; init; } = new();
    public string? Search { get; init; }
    public DateTime? CreatedDate { get; init; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 100 characters.")]
    [Display(Name = "Category Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}

public class CategoryDetailsViewModel
{
    public TicketCategory Category { get; init; } = null!;
    public int TotalTicketCount { get; init; }
    public IReadOnlyList<Ticket> RecentTickets { get; init; } = [];
}

