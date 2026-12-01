using System.Net;
using System.Text.RegularExpressions;
using ITHelpDesk.Enums;

namespace ITHelpDesk.Tests;

public class AllPagesAndRolesIntegrationTests : IAsyncLifetime
{
    private IntegrationTestCluster _cluster = null!;

    private readonly string _adminEmail = "admin.pages@helpdesk.test";
    private readonly string _techEmail = "tech.pages@helpdesk.test";
    private readonly string _empEmail = "emp.pages@helpdesk.test";
    private readonly string _password = $"SecPass#{Guid.NewGuid():N}!5Mm";

    private string _empId = string.Empty;

    public async Task InitializeAsync()
    {
        _cluster = await IntegrationTestCluster.CreateAsync("Development");
        await _cluster.SeedUserAsync(_adminEmail, _password, "Nuwandi Admin", AppRoles.Admin, "IT Administration");
        await _cluster.SeedUserAsync(_techEmail, _password, "Kasun Bandara", AppRoles.Technician, "IT Support");
        var emp = await _cluster.SeedUserAsync(_empEmail, _password, "Dilini Perera", AppRoles.Employee, "Finance");
        _empId = emp.Id;
    }

    public async Task DisposeAsync() => await _cluster.DisposeAsync();

    [Fact]
    public async Task AllControllers_Views_Sidebars_Profile_Settings_And_UserManagement_RenderAndWork()
    {
        var adminClient = _cluster.CreateFrontendCookieClient();
        await SignInAsync(adminClient, _adminEmail, _password);

        var adminDash = await GetOkHtmlAsync(adminClient, "/Dashboard");
        Assert.Contains("Ticket Categories", adminDash);
        Assert.Contains("Ticket Assignments", adminDash);
        Assert.Contains("Priority Management", adminDash);
        Assert.Contains("User Management", adminDash);
        Assert.Contains("Technician Workload", adminDash);

        await GetOkHtmlAsync(adminClient, "/Categories");
        await GetOkHtmlAsync(adminClient, "/Categories/Create");
        await GetOkHtmlAsync(adminClient, "/Categories/Details/1");
        await GetOkHtmlAsync(adminClient, "/Categories/Edit/1");
        await GetOkHtmlAsync(adminClient, "/Tickets");
        await GetOkHtmlAsync(adminClient, "/Tickets/Create");
        await GetOkHtmlAsync(adminClient, "/Assignments");
        await GetOkHtmlAsync(adminClient, "/Priorities");
        await GetOkHtmlAsync(adminClient, "/History");

        var usersHtml = await GetOkHtmlAsync(adminClient, "/Users");
        Assert.Contains("001", usersHtml);
        Assert.Contains("002", usersHtml);
        Assert.Contains("003", usersHtml);

        await GetOkHtmlAsync(adminClient, $"/Users/Details/{_empId}");
        await GetOkHtmlAsync(adminClient, $"/Users/Edit/{_empId}");
        await GetOkHtmlAsync(adminClient, "/Profile");
        await GetOkHtmlAsync(adminClient, "/Settings");

        var techClient = _cluster.CreateFrontendCookieClient();
        await SignInAsync(techClient, _techEmail, _password);

        var techDash = await GetOkHtmlAsync(techClient, "/Dashboard");
        Assert.Contains("Assigned Tickets", techDash);
        Assert.DoesNotContain("User Management", techDash);

        await GetOkHtmlAsync(techClient, "/Assignments/AssignedTickets");
        await GetOkHtmlAsync(techClient, "/Tickets/MyTickets");
        await GetOkHtmlAsync(techClient, "/History");
        await GetOkHtmlAsync(techClient, "/Profile");
        await GetOkHtmlAsync(techClient, "/Settings");

        var techUsersResp = await techClient.GetAsync("/Users");
        Assert.Equal(HttpStatusCode.Redirect, techUsersResp.StatusCode);
        Assert.Contains("AccessDenied", techUsersResp.Headers.Location?.ToString());

        var empClient = _cluster.CreateFrontendCookieClient();
        await SignInAsync(empClient, _empEmail, _password);

        var empDash = await GetOkHtmlAsync(empClient, "/Dashboard");
        Assert.Contains("My Tickets", empDash);
        Assert.DoesNotContain("Assigned Tickets", empDash);

        var profileToken = await GetTokenAsync(empClient, "/Profile");
        var profileUpdate = await empClient.PostAsync("/Profile", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["FullName"] = "Dilini Perera Updated",
            ["Email"] = _empEmail,
            ["Department"] = "Corporate Finance",
            ["__RequestVerificationToken"] = profileToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, profileUpdate.StatusCode);

        var newPass = $"NewPass#{Guid.NewGuid():N}!4Bb";
        var settingsToken = await GetTokenAsync(empClient, "/Settings");
        var passChange = await empClient.PostAsync("/Settings/ChangePassword", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["CurrentPassword"] = _password,
            ["NewPassword"] = newPass,
            ["ConfirmPassword"] = newPass,
            ["__RequestVerificationToken"] = settingsToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, passChange.StatusCode);
    }

    private static async Task<string> GetOkHtmlAsync(HttpClient client, string path)
    {
        var resp = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        return await resp.Content.ReadAsStringAsync();
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        var token = await GetTokenAsync(client, "/Identity/Account/Login");
        var resp = await client.PostAsync("/Identity/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = password,
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, resp.StatusCode);
    }

    private static async Task<string> GetTokenAsync(HttpClient client, string path)
    {
        var html = await GetOkHtmlAsync(client, path);
        var match = Regex.Match(html, @"name=""__RequestVerificationToken""\s+type=""hidden""\s+value=""([^""]+)""");
        if (!match.Success)
        {
            match = Regex.Match(html, @"value=""([^""]+)""\s+name=""__RequestVerificationToken""");
        }
        Assert.True(match.Success);
        return match.Groups[1].Value;
    }
}
