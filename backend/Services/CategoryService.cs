using ITHelpDesk.Data;
using ITHelpDesk.Models;
using ITHelpDesk.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface ICategoryService
{
    Task<CategoryIndexViewModel> GetCategoriesAsync(string? search, DateTime? createdDate, int page = 1, int pageSize = 10);
    Task<IReadOnlyList<TicketCategory>> GetAllForSelectAsync();
    Task<CategoryDetailsViewModel?> GetDetailsAsync(int id);
    Task<TicketCategory?> GetByIdAsync(int id);
    Task<ServiceResult<TicketCategory>> CreateAsync(CategoryFormViewModel model);
    Task<ServiceResult> UpdateAsync(CategoryFormViewModel model);
    Task<ServiceResult> DeleteAsync(int id);
}

public class CategoryService : ICategoryService
{
    private readonly ApplicationDbContext _context;

    public CategoryService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<CategoryIndexViewModel> GetCategoriesAsync(string? search, DateTime? createdDate, int page = 1, int pageSize = 10)
    {
        page = Math.Max(1, page);
        var query = _context.TicketCategories.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(c =>
                c.Name.ToLower().Contains(term) ||
                (c.Description != null && c.Description.ToLower().Contains(term)));
        }

        if (createdDate.HasValue)
        {
            var start = createdDate.Value.Date;
            var end = start.AddDays(1);
            query = query.Where(c => c.CreatedAt >= start && c.CreatedAt < end);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CategoryListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                ActiveTicketCount = c.Tickets.Count(t => !t.IsDeleted)
            })
            .ToListAsync();

        return new CategoryIndexViewModel
        {
            Search = search,
            CreatedDate = createdDate,
            Categories = new PagedResult<CategoryListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<IReadOnlyList<TicketCategory>> GetAllForSelectAsync()
    {
        return await _context.TicketCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<CategoryDetailsViewModel?> GetDetailsAsync(int id)
    {
        var category = await _context.TicketCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category is null)
        {
            return null;
        }

        var ticketQuery = _context.ActiveTickets.Where(t => t.CategoryId == id);
        var count = await ticketQuery.CountAsync();
        var recent = await ticketQuery
            .AsNoTracking()
            .Include(t => t.CreatedBy)
            .Include(t => t.AssignedTo)
            .OrderByDescending(t => t.CreatedAt)
            .Take(10)
            .ToListAsync();

        return new CategoryDetailsViewModel
        {
            Category = category,
            TotalTicketCount = count,
            RecentTickets = recent
        };
    }

    public async Task<TicketCategory?> GetByIdAsync(int id)
    {
        return await _context.TicketCategories.FindAsync(id);
    }

    public async Task<ServiceResult<TicketCategory>> CreateAsync(CategoryFormViewModel model)
    {
        var trimmedName = model.Name.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            return ServiceResult<TicketCategory>.Failure("Category name is required.");
        }

        var duplicateExists = await _context.TicketCategories
            .AnyAsync(c => c.Name.ToLower() == trimmedName.ToLower());

        if (duplicateExists)
        {
            return ServiceResult<TicketCategory>.Failure($"A category named '{trimmedName}' already exists.");
        }

        var category = new TicketCategory
        {
            Name = trimmedName,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.TicketCategories.Add(category);
        await _context.SaveChangesAsync();

        return ServiceResult<TicketCategory>.Success(category, $"Category '{category.Name}' has been created.");
    }

    public async Task<ServiceResult> UpdateAsync(CategoryFormViewModel model)
    {
        var category = await _context.TicketCategories.FindAsync(model.Id);
        if (category is null)
        {
            return ServiceResult.NotFound("Ticket category was not found.");
        }

        var trimmedName = model.Name.Trim();
        if (string.IsNullOrWhiteSpace(trimmedName))
        {
            return ServiceResult.Failure("Category name is required.");
        }

        var duplicateExists = await _context.TicketCategories
            .AnyAsync(c => c.Id != model.Id && c.Name.ToLower() == trimmedName.ToLower());

        if (duplicateExists)
        {
            return ServiceResult.Failure($"Another category named '{trimmedName}' already exists.");
        }

        category.Name = trimmedName;
        category.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        category.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return ServiceResult.Success($"Category '{category.Name}' has been updated.");
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var category = await _context.TicketCategories.FindAsync(id);
        if (category is null)
        {
            return ServiceResult.NotFound("Ticket category was not found.");
        }

        var hasTickets = await _context.Tickets.AnyAsync(t => t.CategoryId == id);
        if (hasTickets)
        {
            return ServiceResult.Failure($"Cannot delete category '{category.Name}' because it is associated with existing tickets.");
        }

        _context.TicketCategories.Remove(category);
        await _context.SaveChangesAsync();

        return ServiceResult.Success($"Category '{category.Name}' has been deleted.");
    }
}

