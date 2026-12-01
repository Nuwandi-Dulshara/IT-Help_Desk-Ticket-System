using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using ITHelpDesk.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Tests;

public sealed class TestServiceHarness : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    public ServiceProvider Services { get; }
    public ApplicationDbContext Context { get; }
    public UserManager<ApplicationUser> UserManager { get; }
    public ICategoryService CategoryService { get; }
    public ITicketService TicketService { get; }
    public IAssignmentService AssignmentService { get; }
    public IPriorityService PriorityService { get; }
    public ITicketStatusService StatusService { get; }
    public IResolutionService ResolutionService { get; }
    public IDashboardService DashboardService { get; }
    public IUserService UserService { get; }
    public IHistoryService HistoryService { get; }

    private TestServiceHarness(SqliteConnection connection, ServiceProvider provider)
    {
        _connection = connection;
        Services = provider;
        Context = provider.GetRequiredService<ApplicationDbContext>();
        UserManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        CategoryService = provider.GetRequiredService<ICategoryService>();
        TicketService = provider.GetRequiredService<ITicketService>();
        AssignmentService = provider.GetRequiredService<IAssignmentService>();
        PriorityService = provider.GetRequiredService<IPriorityService>();
        StatusService = provider.GetRequiredService<ITicketStatusService>();
        ResolutionService = provider.GetRequiredService<IResolutionService>();
        DashboardService = provider.GetRequiredService<IDashboardService>();
        UserService = provider.GetRequiredService<IUserService>();
        HistoryService = provider.GetRequiredService<IHistoryService>();
    }

    public static async Task<TestServiceHarness> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging(b => b.SetMinimumLevel(LogLevel.Warning));
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseSqlite(connection));

        services.AddIdentityCore<ApplicationUser>(opts =>
        {
            opts.User.RequireUniqueEmail = true;
            opts.Password.RequiredLength = 8;
            opts.Password.RequireDigit = true;
            opts.Password.RequireUppercase = true;
            opts.Password.RequireLowercase = true;
            opts.Password.RequireNonAlphanumeric = true;
        })
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddScoped<IHistoryService, HistoryService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<ITicketStatusService, TicketStatusService>();
        services.AddScoped<IAssignmentService, AssignmentService>();
        services.AddScoped<IPriorityService, PriorityService>();
        services.AddScoped<IResolutionService, ResolutionService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IUserService, UserService>();

        var provider = services.BuildServiceProvider();
        var db = provider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }

        db.TicketCategories.AddRange(
            new TicketCategory { Name = "Hardware", Description = "Hardware devices" },
            new TicketCategory { Name = "Software", Description = "Software apps" },
            new TicketCategory { Name = "Network", Description = "Connectivity" }
        );
        await db.SaveChangesAsync();

        return new TestServiceHarness(connection, provider);
    }

    public async Task<ApplicationUser> CreateUserAsync(string email, string fullName, string role, bool isActive = true, string department = "Engineering")
    {
        var nextDisplay = (await Context.Users.MaxAsync(u => (int?)u.DisplayNumber) ?? 0) + 1;
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            Department = department,
            IsActive = isActive,
            DisplayNumber = nextDisplay,
            CreatedAt = DateTime.UtcNow
        };

        var dynamicPass = $"Valid#{Guid.NewGuid():N}!9Aa";
        var res = await UserManager.CreateAsync(user, dynamicPass);
        Assert.True(res.Succeeded, string.Join("; ", res.Errors.Select(e => e.Description)));
        await UserManager.AddToRoleAsync(user, role);
        return user;
    }

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

