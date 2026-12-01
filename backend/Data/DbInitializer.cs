using ITHelpDesk.Authentication;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Data;

public static class DbInitializer
{
    private static readonly (string Name, string Description)[] DefaultCategories =
    [
        ("Hardware", "Desktops, laptops, monitors, printers, peripherals, and physical equipment issues."),
        ("Software", "Operating systems, productivity suites, business applications, installations, and updates."),
        ("Network", "Wi-Fi, VPN, LAN connectivity, firewall access, DNS, and internet performance issues."),
        ("Email and Communication", "Corporate email, calendars, collaboration platforms, and messaging tools."),
        ("Security", "Suspicious activity, MFA, endpoint protection, compliance, and security incidents."),
        ("Account and Access", "Password resets, user provisioning, directory permissions, and shared drive access."),
        ("Other", "General IT inquiries and technical requests not covered by standard categories.")
    ];

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var existingNames = await context.TicketCategories
            .Select(c => c.Name.ToLower())
            .ToListAsync();

        var existingSet = new HashSet<string>(existingNames, StringComparer.OrdinalIgnoreCase);
        var categoriesAdded = false;

        foreach (var (name, description) in DefaultCategories)
        {
            if (!existingSet.Contains(name))
            {
                context.TicketCategories.Add(new TicketCategory
                {
                    Name = name,
                    Description = description,
                    CreatedAt = DateTime.UtcNow
                });
                categoriesAdded = true;
            }
        }

        if (categoriesAdded)
        {
            await context.SaveChangesAsync();
        }

        // Ensure all existing users have stable sequential DisplayNumbers
        var unnumberedUsers = await context.Users
            .Where(u => u.DisplayNumber <= 0)
            .OrderBy(u => u.CreatedAt)
            .ToListAsync();

        if (unnumberedUsers.Count > 0)
        {
            var maxDisplay = await context.Users.MaxAsync(u => (int?)u.DisplayNumber) ?? 0;
            foreach (var u in unnumberedUsers)
            {
                u.DisplayNumber = ++maxDisplay;
            }
            await context.SaveChangesAsync();
        }

        // Provision optional accounts securely from external configuration (User Secrets / Environment Variables)
        var seedOptions = configuration.GetSection(SeedAccountsOptions.SectionName).Get<SeedAccountsOptions>();
        if (seedOptions is not null)
        {
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            await ProvisionAccountIfConfiguredAsync(context, userManager, seedOptions.Admin, AppRoles.Admin, "IT Administration", logger);
            await ProvisionAccountIfConfiguredAsync(context, userManager, seedOptions.Technician, AppRoles.Technician, "IT Operations", logger);
            await ProvisionAccountIfConfiguredAsync(context, userManager, seedOptions.Employee, AppRoles.Employee, "Operations", logger);
        }
    }

    private static async Task ProvisionAccountIfConfiguredAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        SeedAccountEntry? entry,
        string role,
        string defaultDepartment,
        ILogger logger)
    {
        if (entry is null || string.IsNullOrWhiteSpace(entry.Email) || string.IsNullOrWhiteSpace(entry.Password))
        {
            return;
        }

        var email = entry.Email.Trim();
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, role))
            {
                await userManager.AddToRoleAsync(existingUser, role);
            }
            return;
        }

        var nextDisplayNumber = (await context.Users.MaxAsync(u => (int?)u.DisplayNumber) ?? 0) + 1;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = string.IsNullOrWhiteSpace(entry.FullName) ? $"{role} User" : entry.FullName.Trim(),
            Department = string.IsNullOrWhiteSpace(entry.Department) ? defaultDepartment : entry.Department.Trim(),
            IsActive = true,
            DisplayNumber = nextDisplayNumber,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, entry.Password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
            logger.LogInformation("Provisioned initial {Role} account for {Email}.", role, email);
        }
        else
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            logger.LogWarning("Failed to provision {Role} account for {Email}: {Errors}", role, email, errors);
        }
    }
}

