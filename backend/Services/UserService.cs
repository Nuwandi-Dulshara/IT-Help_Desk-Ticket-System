using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Services;

public interface IUserService
{
    Task<UserManagementIndexViewModel> GetUsersAsync(string? search, string? roleFilter, string? statusFilter, int page = 1, int pageSize = 10);
    Task<UserDetailsViewModel?> GetUserDetailsAsync(string id);
    Task<EditUserViewModel?> GetUserForEditAsync(string id);
    Task<ServiceResult> UpdateUserAsync(EditUserViewModel model);
    Task<ServiceResult> ChangeUserRoleAsync(string userId, string newRole);
    Task<ServiceResult> SetAccountStatusAsync(string userId, bool activate);
    Task<ProfileViewModel?> GetProfileAsync(string userId);
    Task<ServiceResult> UpdateProfileAsync(string userId, ProfileViewModel model);
}

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<UserManagementIndexViewModel> GetUsersAsync(
        string? search,
        string? roleFilter,
        string? statusFilter,
        int page = 1,
        int pageSize = 10)
    {
        page = Math.Max(1, page);

        var allUsers = await _context.Users
            .AsNoTracking()
            .OrderBy(u => u.DisplayNumber)
            .ThenBy(u => u.CreatedAt)
            .ToListAsync();

        var userRolesLookup = await (from ur in _context.UserRoles
                                     join r in _context.Roles on ur.RoleId equals r.Id
                                     select new { ur.UserId, RoleName = r.Name })
            .ToListAsync();

        var roleMap = userRolesLookup
            .GroupBy(x => x.UserId)
            .ToDictionary(g => g.Key, g => g.First().RoleName ?? AppRoles.Employee);

        var projected = allUsers.Select(u => new UserListItemViewModel
        {
            Id = u.Id,
            FormattedId = u.FormattedId,
            FullName = u.FullName,
            Email = u.Email ?? string.Empty,
            Department = u.Department,
            Role = roleMap.GetValueOrDefault(u.Id, AppRoles.Employee),
            IsActive = u.IsActive,
            CreatedAt = u.CreatedAt
        }).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            projected = projected.Where(u =>
                u.FullName.ToLowerInvariant().Contains(term) ||
                u.Email.ToLowerInvariant().Contains(term) ||
                u.Department.ToLowerInvariant().Contains(term) ||
                u.FormattedId.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(roleFilter) && AppRoles.All.Contains(roleFilter))
        {
            projected = projected.Where(u => u.Role == roleFilter);
        }

        if (statusFilter == "active")
        {
            projected = projected.Where(u => u.IsActive);
        }
        else if (statusFilter == "inactive")
        {
            projected = projected.Where(u => !u.IsActive);
        }

        var filteredList = projected.ToList();
        var totalCount = filteredList.Count;
        var items = filteredList
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new UserManagementIndexViewModel
        {
            Search = search,
            RoleFilter = roleFilter,
            StatusFilter = statusFilter,
            Users = new PagedResult<UserListItemViewModel>
            {
                Items = items,
                PageNumber = page,
                PageSize = pageSize,
                TotalCount = totalCount
            }
        };
    }

    public async Task<UserDetailsViewModel?> GetUserDetailsAsync(string id)
    {
        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        var createdCount = await _context.ActiveTickets.CountAsync(t => t.CreatedById == id);
        var assignedCount = await _context.ActiveTickets.CountAsync(t => t.AssignedToId == id);
        var resolvedCount = await _context.TicketResolutions.CountAsync(r => r.ResolvedById == id && r.Ticket != null && !r.Ticket.IsDeleted);

        return new UserDetailsViewModel
        {
            User = user,
            Role = roles.FirstOrDefault() ?? AppRoles.Employee,
            CreatedTicketsCount = createdCount,
            AssignedTicketsCount = assignedCount,
            ResolvedTicketsCount = resolvedCount
        };
    }

    public async Task<EditUserViewModel?> GetUserForEditAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new EditUserViewModel
        {
            Id = user.Id,
            FormattedId = user.FormattedId,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Department = user.Department,
            Role = roles.FirstOrDefault() ?? AppRoles.Employee,
            IsActive = user.IsActive
        };
    }

    public async Task<ServiceResult> UpdateUserAsync(EditUserViewModel model)
    {
        if (!AppRoles.All.Contains(model.Role))
        {
            return ServiceResult.Failure("Invalid user role specified.");
        }

        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null)
        {
            return ServiceResult.NotFound("User account not found.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        bool isCurrentlyAdmin = currentRoles.Contains(AppRoles.Admin);

        // Guard against disabling or demoting the last active administrator
        if (isCurrentlyAdmin && user.IsActive && (!model.IsActive || model.Role != AppRoles.Admin))
        {
            if (await CountActiveAdminsAsync() <= 1)
            {
                return ServiceResult.Failure("Cannot deactivate or remove Admin privileges from the last active administrator account.");
            }
        }

        var trimmedEmail = model.Email.Trim();
        var existingByEmail = await _userManager.FindByEmailAsync(trimmedEmail);
        if (existingByEmail is not null && existingByEmail.Id != user.Id)
        {
            return ServiceResult.Failure("Another user account is already registered with this email address.");
        }

        user.FullName = model.FullName.Trim();
        user.Department = model.Department.Trim();
        user.Email = trimmedEmail;
        user.UserName = trimmedEmail;

        bool wasActive = user.IsActive;
        user.IsActive = model.IsActive;

        var updateRes = await _userManager.UpdateAsync(user);
        if (!updateRes.Succeeded)
        {
            return ServiceResult.Failure(string.Join("; ", updateRes.Errors.Select(e => e.Description)));
        }

        if (!currentRoles.Contains(model.Role) || currentRoles.Count > 1)
        {
            if (currentRoles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }
            await _userManager.AddToRoleAsync(user, model.Role);
            await _userManager.UpdateSecurityStampAsync(user);
        }
        else if (wasActive && !user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return ServiceResult.Success($"Account #{user.FormattedId} ({user.FullName}) has been updated.");
    }

    public async Task<ServiceResult> ChangeUserRoleAsync(string userId, string newRole)
    {
        if (!AppRoles.All.Contains(newRole))
        {
            return ServiceResult.Failure("Invalid role selected.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult.NotFound("User account not found.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (currentRoles.Contains(AppRoles.Admin) && newRole != AppRoles.Admin && user.IsActive)
        {
            if (await CountActiveAdminsAsync() <= 1)
            {
                return ServiceResult.Failure("Cannot change the role of the last active administrator account.");
            }
        }

        if (currentRoles.Count > 0)
        {
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
        }

        await _userManager.AddToRoleAsync(user, newRole);
        await _userManager.UpdateSecurityStampAsync(user);

        return ServiceResult.Success($"{user.FullName}'s role has been updated to {newRole}.");
    }

    public async Task<ServiceResult> SetAccountStatusAsync(string userId, bool activate)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult.NotFound("User account not found.");
        }

        if (!activate && user.IsActive && await _userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            if (await CountActiveAdminsAsync() <= 1)
            {
                return ServiceResult.Failure("Cannot deactivate the last active administrator account.");
            }
        }

        user.IsActive = activate;
        await _userManager.UpdateAsync(user);

        if (!activate)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        return ServiceResult.Success(activate
            ? $"{user.FullName}'s account has been activated."
            : $"{user.FullName}'s account has been deactivated.");
    }

    public async Task<ProfileViewModel?> GetProfileAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new ProfileViewModel
        {
            FormattedId = user.FormattedId,
            Role = roles.FirstOrDefault() ?? AppRoles.Employee,
            CreatedAt = user.CreatedAt,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Department = user.Department
        };
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, ProfileViewModel model)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return ServiceResult.NotFound("User profile not found.");
        }

        var trimmedEmail = model.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(trimmedEmail);
        if (existing is not null && existing.Id != user.Id)
        {
            return ServiceResult.Failure("That email address is already in use by another account.");
        }

        user.FullName = model.FullName.Trim();
        user.Department = model.Department.Trim();
        user.Email = trimmedEmail;
        user.UserName = trimmedEmail;

        var res = await _userManager.UpdateAsync(user);
        if (!res.Succeeded)
        {
            return ServiceResult.Failure(string.Join("; ", res.Errors.Select(e => e.Description)));
        }

        return ServiceResult.Success("Your profile information has been updated.");
    }

    private async Task<int> CountActiveAdminsAsync()
    {
        var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
        return admins.Count(a => a.IsActive);
    }
}

