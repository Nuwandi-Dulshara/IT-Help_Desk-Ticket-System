using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using ITHelpDesk.Contracts;
using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ITHelpDesk.Tests;

public class FullLifecycleIntegrationTests : IAsyncLifetime
{
    private IntegrationTestCluster _cluster = null!;

    private readonly string _adminEmail = "admin.integration@helpdesk.test";
    private readonly string _techEmail = "tech.integration@helpdesk.test";
    private readonly string _empEmail = "employee.integration@helpdesk.test";
    private readonly string _password = $"SecPass#{Guid.NewGuid():N}!8Zz";

    private string _techUserId = string.Empty;

    public async Task InitializeAsync()
    {
        _cluster = await IntegrationTestCluster.CreateAsync("Testing");
        await _cluster.SeedUserAsync(_adminEmail, _password, "Integration Admin", AppRoles.Admin, "IT Governance");
        var tech = await _cluster.SeedUserAsync(_techEmail, _password, "Integration Technician", AppRoles.Technician, "IT Support");
        _techUserId = tech.Id;
    }

    public async Task DisposeAsync() => await _cluster.DisposeAsync();

    [Fact]
    public async Task BackendApi_Health_And_DirectTokenAuth_WorkIndependently()
    {
        var apiClient = _cluster.CreateBackendApiClient();

        var healthResp = await apiClient.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);

        var unauthTickets = await apiClient.GetAsync("/api/tickets");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthTickets.StatusCode);

        var loginResp = await apiClient.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = _adminEmail,
            Password = _password
        });
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var authDto = await loginResp.Content.ReadFromJsonAsync<AuthUserDto>();
        Assert.NotNull(authDto);
        Assert.False(string.IsNullOrWhiteSpace(authDto!.Token));

        apiClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authDto.Token);

        var dashResp = await apiClient.GetAsync("/api/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);
    }

    [Fact]
    public async Task Auth_Registration_DuplicatePrevention_InvalidLogin_And_RoleAuthorization()
    {
        var client = _cluster.CreateFrontendCookieClient();

        var unauthResp = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, unauthResp.StatusCode);
        Assert.Contains("/Identity/Account/Login", unauthResp.Headers.Location?.ToString());

        var loginToken = await GetAntiForgeryTokenAsync(client, "/Identity/Account/Login");
        var badLogin = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = _adminEmail,
            ["Input.Password"] = "WrongPassword!123",
            ["__RequestVerificationToken"] = loginToken
        }));
        var badHtml = await badLogin.Content.ReadAsStringAsync();
        Assert.Contains("Invalid email address or password", badHtml);

        var regEmail = "new.employee@helpdesk.test";
        var regToken = await GetAntiForgeryTokenAsync(client, "/Identity/Account/Register");
        var regResp = await client.PostAsync("/Identity/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.FullName"] = "Sanduni Perera",
            ["Input.Email"] = regEmail,
            ["Input.Department"] = "Finance",
            ["Input.Password"] = _password,
            ["Input.ConfirmPassword"] = _password,
            ["__RequestVerificationToken"] = regToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);
        Assert.Equal("/Dashboard", regResp.Headers.Location?.OriginalString);

        var catResp = await client.GetAsync("/Categories");
        Assert.Equal(HttpStatusCode.Redirect, catResp.StatusCode);
        Assert.Contains("/Identity/Account/AccessDenied", catResp.Headers.Location?.ToString());

        var anonClient = _cluster.CreateFrontendCookieClient();
        var dupToken = await GetAntiForgeryTokenAsync(anonClient, "/Identity/Account/Register");
        var dupResp = await anonClient.PostAsync("/Identity/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.FullName"] = "Duplicate User",
            ["Input.Email"] = regEmail,
            ["Input.Department"] = "HR",
            ["Input.Password"] = _password,
            ["Input.ConfirmPassword"] = _password,
            ["__RequestVerificationToken"] = dupToken
        }));
        var dupHtml = await dupResp.Content.ReadAsStringAsync();
        Assert.Contains("already exists", dupHtml);
    }

    [Fact]
    public async Task Complete_12Step_TicketLifecycle_FrontendToBackend_EndToEnd()
    {
        var empClient = _cluster.CreateFrontendCookieClient();
        var regToken = await GetAntiForgeryTokenAsync(empClient, "/Identity/Account/Register");
        var regResp = await empClient.PostAsync("/Identity/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.FullName"] = "Lifecycle Employee",
            ["Input.Email"] = _empEmail,
            ["Input.Department"] = "Operations",
            ["Input.Password"] = _password,
            ["Input.ConfirmPassword"] = _password,
            ["__RequestVerificationToken"] = regToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);

        int categoryId;
        using (var scope = _cluster.BackendFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            categoryId = await db.TicketCategories.OrderBy(c => c.Id).Select(c => c.Id).FirstAsync();
        }

        var createToken = await GetAntiForgeryTokenAsync(empClient, "/Tickets/Create");
        var createResp = await empClient.PostAsync("/Tickets/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Subject"] = "Workstation dual monitor flickering",
            ["Description"] = "Secondary HDMI monitor flickers intermittently after dock firmware update.",
            ["CategoryId"] = categoryId.ToString(),
            ["Priority"] = TicketPriority.High.ToString(),
            ["__RequestVerificationToken"] = createToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);

        int ticketId;
        using (var scope = _cluster.BackendFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            ticketId = await db.ActiveTickets.Where(t => t.Subject.Contains("flickering")).Select(t => t.Id).SingleAsync();
        }

        var adminClient = _cluster.CreateFrontendCookieClient();
        await SignInAsync(adminClient, _adminEmail, _password);

        var assignToken = await GetAntiForgeryTokenAsync(adminClient, $"/Assignments/Assign/{ticketId}");
        var assignResp = await adminClient.PostAsync("/Assignments/Assign", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["TicketId"] = ticketId.ToString(),
            ["TechnicianId"] = _techUserId,
            ["Notes"] = "Inspect DisplayPort/HDMI dock cable and GPU driver.",
            ["__RequestVerificationToken"] = assignToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, assignResp.StatusCode);

        var techClient = _cluster.CreateFrontendCookieClient();
        await SignInAsync(techClient, _techEmail, _password);

        var techDetailsToken = await GetAntiForgeryTokenAsync(techClient, $"/Tickets/Details/{ticketId}");
        var startResp = await techClient.PostAsync($"/Tickets/StartProgress/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = techDetailsToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, startResp.StatusCode);

        var resolveToken = await GetAntiForgeryTokenAsync(techClient, $"/History/Resolve/{ticketId}");
        var resolveResp = await techClient.PostAsync("/History/Resolve", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["TicketId"] = ticketId.ToString(),
            ["ResolutionSummary"] = "Replaced faulty HDMI cable and updated display driver",
            ["ResolutionNotes"] = "Swapped dock HDMI 2.0 cable and installed latest WHQL graphics driver v31.0.",
            ["__RequestVerificationToken"] = resolveToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, resolveResp.StatusCode);

        var empCloseToken = await GetAntiForgeryTokenAsync(empClient, $"/Tickets/Details/{ticketId}");
        var closeResp = await empClient.PostAsync($"/Tickets/Close/{ticketId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = empCloseToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, closeResp.StatusCode);

        var empReopenToken = await GetAntiForgeryTokenAsync(empClient, $"/Tickets/Details/{ticketId}");
        var reopenResp = await empClient.PostAsync("/Tickets/Reopen", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["TicketId"] = ticketId.ToString(),
            ["Reason"] = "Monitor started flickering again when docking after sleep.",
            ["__RequestVerificationToken"] = empReopenToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, reopenResp.StatusCode);

        using (var scope = _cluster.BackendFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var ticket = await db.ActiveTickets
                .Include(t => t.History)
                .Include(t => t.Resolutions)
                .SingleAsync(t => t.Id == ticketId);

            Assert.Equal(TicketStatus.Reopened, ticket.Status);
            Assert.Single(ticket.Resolutions);

            var actions = ticket.History.Select(h => h.ActionType).ToList();
            Assert.Contains(TicketActionTypes.Created, actions);
            Assert.Contains(TicketActionTypes.Assigned, actions);
            Assert.Contains(TicketActionTypes.StatusChanged, actions);
            Assert.Contains(TicketActionTypes.Resolved, actions);
            Assert.Contains(TicketActionTypes.Closed, actions);
            Assert.Contains(TicketActionTypes.Reopened, actions);
        }
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        var token = await GetAntiForgeryTokenAsync(client, "/Identity/Account/Login");
        var resp = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
    }

    private static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, @"name=""__RequestVerificationToken""\s+type=""hidden""\s+value=""([^""]+)""");
        if (!match.Success)
        {
            match = Regex.Match(html, @"value=""([^""]+)""\s+name=""__RequestVerificationToken""");
        }
        Assert.True(match.Success, $"Anti-forgery token not found on page {path}");
        return match.Groups[1].Value;
    }
}
