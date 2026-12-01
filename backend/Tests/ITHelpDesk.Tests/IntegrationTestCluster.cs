using ITHelpDesk.Data;
using ITHelpDesk.Frontend;
using ITHelpDesk.Frontend.ApiServices;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ITHelpDesk.Tests;

public sealed class IntegrationTestCluster : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    public WebApplicationFactory<BackendEntryPoint> BackendFactory { get; }
    public WebApplicationFactory<FrontendEntryPoint> FrontendFactory { get; }

    private IntegrationTestCluster(
        SqliteConnection connection,
        WebApplicationFactory<BackendEntryPoint> backendFactory,
        WebApplicationFactory<FrontendEntryPoint> frontendFactory)
    {
        _connection = connection;
        BackendFactory = backendFactory;
        FrontendFactory = frontendFactory;
    }

    public static async Task<IntegrationTestCluster> CreateAsync(string environment = "Development")
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var backendFactory = new WebApplicationFactory<BackendEntryPoint>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureServices(services =>
            {
                var dbOpt = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
                if (dbOpt is not null)
                {
                    services.Remove(dbOpt);
                }
                services.AddDbContext<ApplicationDbContext>(opts => opts.UseSqlite(connection));
            });
        });

        _ = backendFactory.Services;

        var frontendFactory = new WebApplicationFactory<FrontendEntryPoint>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureServices(services =>
            {
                services.AddScoped<IHelpDeskApiClient>(sp =>
                {
                    var backendClient = backendFactory.CreateClient(new WebApplicationFactoryClientOptions
                    {
                        BaseAddress = new Uri("http://localhost:5150"),
                        AllowAutoRedirect = false
                    });
                    var accessor = sp.GetRequiredService<IHttpContextAccessor>();
                    return new HelpDeskApiClient(backendClient, accessor);
                });
            });
        });

        _ = frontendFactory.Services;

        return new IntegrationTestCluster(connection, backendFactory, frontendFactory);
    }

    public HttpClient CreateFrontendCookieClient() =>
        FrontendFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    public HttpClient CreateBackendApiClient() =>
        BackendFactory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

    public async Task<ApplicationUser> SeedUserAsync(string email, string password, string fullName, string role, string department = "IT")
    {
        using var scope = BackendFactory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            return existing;
        }

        var nextDisplay = (await db.Users.MaxAsync(u => (int?)u.DisplayNumber) ?? 0) + 1;
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            Department = department,
            IsActive = true,
            DisplayNumber = nextDisplay,
            CreatedAt = DateTime.UtcNow
        };

        var result = await userManager.CreateAsync(user, password);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(e => e.Description)));
        await userManager.AddToRoleAsync(user, role);
        return user;
    }

    public async ValueTask DisposeAsync()
    {
        await FrontendFactory.DisposeAsync();
        await BackendFactory.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
