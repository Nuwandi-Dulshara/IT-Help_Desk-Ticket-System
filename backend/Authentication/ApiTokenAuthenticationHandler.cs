using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ITHelpDesk.Data;
using ITHelpDesk.Enums;
using ITHelpDesk.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ITHelpDesk.Authentication;

public record TokenPayload(
    string UserId,
    string Email,
    string FullName,
    string Department,
    string Role,
    string FormattedId,
    string SecurityStamp,
    DateTime ExpiresAtUtc);

public interface IApiTokenService
{
    string CreateToken(ApplicationUser user, string role, bool rememberMe);
    TokenPayload? ValidateFormat(string rawToken);
}

public class ApiTokenService : IApiTokenService
{
    private readonly IDataProtector _protector;

    public ApiTokenService(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("ITHelpDesk.Backend.AuthToken.v1");
    }

    public string CreateToken(ApplicationUser user, string role, bool rememberMe)
    {
        var lifetime = rememberMe ? TimeSpan.FromDays(7) : TimeSpan.FromHours(8);
        var payload = new TokenPayload(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.Department,
            role,
            user.FormattedId,
            user.SecurityStamp ?? string.Empty,
            DateTime.UtcNow.Add(lifetime));

        return _protector.Protect(JsonSerializer.Serialize(payload));
    }

    public TokenPayload? ValidateFormat(string rawToken)
    {
        try
        {
            var json = _protector.Unprotect(rawToken);
            var payload = JsonSerializer.Deserialize<TokenPayload>(json);
            if (payload is null || payload.ExpiresAtUtc <= DateTime.UtcNow)
            {
                return null;
            }
            return payload;
        }
        catch
        {
            return null;
        }
    }
}

public class ApiTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "ApiBearer";

    private readonly IApiTokenService _tokenService;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApiTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IApiTokenService tokenService,
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _tokenService = tokenService;
        _context = context;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var rawToken = authHeader["Bearer ".Length..].Trim();
        var payload = _tokenService.ValidateFormat(rawToken);
        if (payload is null)
        {
            return AuthenticateResult.Fail("Invalid or expired token.");
        }

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == payload.UserId);
        if (user is null || !user.IsActive)
        {
            Response.Headers["X-Account-Status"] = "Deactivated";
            return AuthenticateResult.Fail("User account is inactive.");
        }

        if (!string.Equals(user.SecurityStamp ?? string.Empty, payload.SecurityStamp, StringComparison.Ordinal))
        {
            Response.Headers["X-Account-Status"] = "SecurityStampChanged";
            return AuthenticateResult.Fail("Session invalidated.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var currentRole = roles.FirstOrDefault() ?? AppRoles.Employee;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.Email ?? user.FullName),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Role, currentRole),
            new("FullName", user.FullName),
            new("Department", user.Department),
            new("FormattedId", user.FormattedId)
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}

