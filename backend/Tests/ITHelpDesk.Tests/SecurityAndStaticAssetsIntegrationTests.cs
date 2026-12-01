using System.Net;
using System.Text.RegularExpressions;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace ITHelpDesk.Tests;

public class SecurityAndStaticAssetsIntegrationTests : IAsyncLifetime
{
    private IntegrationTestCluster _cluster = null!;
    private readonly string _password = $"SecPass#{Guid.NewGuid():N}!7Qq";

    public async Task InitializeAsync()
    {
        _cluster = await IntegrationTestCluster.CreateAsync("Testing");
    }

    public async Task DisposeAsync() => await _cluster.DisposeAsync();

    [Fact]
    public async Task PublicPages_Health_And_FrontendStaticAssets_AreServedIndependently()
    {
        var client = _cluster.FrontendFactory.CreateClient();

        var healthResp = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthResp.StatusCode);

        var homeResp = await client.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, homeResp.StatusCode);

        var aboutResp = await client.GetAsync("/Home/About");
        Assert.Equal(HttpStatusCode.OK, aboutResp.StatusCode);

        var cssResp = await client.GetAsync("/css/site.css");
        Assert.Equal(HttpStatusCode.OK, cssResp.StatusCode);
        var cssText = await cssResp.Content.ReadAsStringAsync();
        Assert.Contains("--color-sidebar: #142236", cssText);
        Assert.Contains("--color-primary: #2563EB", cssText);

        var logoResp = await client.GetAsync("/images/logo.svg");
        Assert.Equal(HttpStatusCode.OK, logoResp.StatusCode);
    }

    [Fact]
    public async Task DeactivatedUser_SessionIsImmediatelyInvalidated_AcrossFrontendAndBackend()
    {
        var client = _cluster.CreateFrontendCookieClient();

        var email = "active.then.disabled@helpdesk.test";
        var regToken = await GetTokenAsync(client, "/Identity/Account/Register");
        var regResp = await client.PostAsync("/Identity/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.FullName"] = "Temporary Employee",
            ["Input.Email"] = email,
            ["Input.Department"] = "Marketing",
            ["Input.Password"] = _password,
            ["Input.ConfirmPassword"] = _password,
            ["__RequestVerificationToken"] = regToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);

        var okDash = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.OK, okDash.StatusCode);

        using (var scope = _cluster.BackendFactory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByEmailAsync(email);
            user!.IsActive = false;
            await userManager.UpdateAsync(user);
        }

        var kickedResp = await client.GetAsync("/Dashboard");
        Assert.Equal(HttpStatusCode.Redirect, kickedResp.StatusCode);
        Assert.Contains("deactivated=True", kickedResp.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<string> GetTokenAsync(HttpClient client, string path)
    {
        var resp = await client.GetAsync(path);
        resp.EnsureSuccessStatusCode();
        var html = await resp.Content.ReadAsStringAsync();
        var match = Regex.Match(html, @"name=""__RequestVerificationToken""\s+type=""hidden""\s+value=""([^""]+)""");
        if (!match.Success)
        {
            match = Regex.Match(html, @"value=""([^""]+)""\s+name=""__RequestVerificationToken""");
        }
        return match.Groups[1].Value;
    }
}
