using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ITHelpDesk.Frontend.Models;
using Microsoft.AspNetCore.WebUtilities;

namespace ITHelpDesk.Frontend.ApiServices;

public class ApiResult<T>
{
    public bool Succeeded { get; init; }
    public T? Data { get; init; }
    public string? Message { get; init; }
    public HttpStatusCode StatusCode { get; init; }
    public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;
    public bool IsForbidden => StatusCode == HttpStatusCode.Forbidden;
    public bool IsNotFound => StatusCode == HttpStatusCode.NotFound;
    public bool IsDeactivated { get; init; }
}

public interface IHelpDeskApiClient
{
    Task<ApiResult<AuthUserDto>> LoginAsync(string email, string password, bool rememberMe);
    Task<ApiResult<AuthUserDto>> RegisterAsync(string fullName, string email, string department, string password);
    Task<ApiResult<AuthUserDto>> ChangePasswordAsync(string currentPassword, string newPassword);

    Task<ApiResult<DashboardViewModel>> GetDashboardAsync();

    Task<ApiResult<CategoryIndexViewModel>> GetCategoriesAsync(string? search, DateTime? createdDate, int page = 1);
    Task<ApiResult<IReadOnlyList<TicketCategory>>> GetAllCategoriesAsync();
    Task<ApiResult<CategoryDetailsViewModel>> GetCategoryDetailsAsync(int id);
    Task<ApiResult<CategoryFormViewModel>> GetCategoryForEditAsync(int id);
    Task<ApiResult<ApiMessageDto>> CreateCategoryAsync(CategoryFormViewModel model);
    Task<ApiResult<ApiMessageDto>> UpdateCategoryAsync(int id, CategoryFormViewModel model);
    Task<ApiResult<ApiMessageDto>> DeleteCategoryAsync(int id);

    Task<ApiResult<TicketIndexViewModel>> GetAllTicketsAsync(TicketFilterViewModel filter);
    Task<ApiResult<TicketIndexViewModel>> GetMyTicketsAsync(TicketFilterViewModel filter);
    Task<ApiResult<TicketDetailsViewModel>> GetTicketDetailsAsync(int id);
    Task<ApiResult<EditTicketViewModel>> GetTicketForEditAsync(int id);
    Task<ApiResult<ApiMessageDto>> CreateTicketAsync(CreateTicketViewModel model);
    Task<ApiResult<ApiMessageDto>> UpdateTicketAsync(int id, EditTicketViewModel model);
    Task<ApiResult<ApiMessageDto>> DeleteTicketAsync(int id);
    Task<ApiResult<ApiMessageDto>> StartProgressAsync(int id, string? notes);
    Task<ApiResult<ApiMessageDto>> CloseTicketAsync(int id, string? notes);
    Task<ApiResult<ApiMessageDto>> ReopenTicketAsync(int id, string reason);
    Task<ApiResult<ApiMessageDto>> ChangeTicketStatusAsync(int id, TicketStatus newStatus, string? notes);

    Task<ApiResult<AssignmentIndexViewModel>> GetAssignmentsAsync(string? search, string? assignmentState, int? categoryId, TicketPriority? priority, TicketStatus? status, int page = 1);
    Task<ApiResult<AssignedTicketsViewModel>> GetAssignedTicketsAsync(string? search, int? categoryId, TicketPriority? priority, TicketStatus? status, int page = 1);
    Task<ApiResult<AssignTicketViewModel>> GetAssignFormAsync(int ticketId);
    Task<ApiResult<ApiMessageDto>> AssignTicketAsync(int ticketId, string technicianId, string? notes);

    Task<ApiResult<PriorityIndexViewModel>> GetPrioritiesAsync(string? search, TicketPriority? priority, TicketStatus? status, int? categoryId, string sortBy, int page = 1);
    Task<ApiResult<ApiMessageDto>> UpdatePriorityAsync(UpdatePriorityInputModel model);

    Task<ApiResult<ResolutionHistoryIndexViewModel>> GetResolutionHistoryAsync(ResolutionFilterViewModel filter);
    Task<ApiResult<ResolveTicketViewModel>> GetResolveFormAsync(int ticketId);
    Task<ApiResult<ApiMessageDto>> ResolveTicketAsync(ResolveTicketViewModel model);
    Task<ApiResult<ResolutionDetailsViewModel>> GetResolutionDetailsAsync(int id);

    Task<ApiResult<UserManagementIndexViewModel>> GetUsersAsync(string? search, string? roleFilter, string? statusFilter, int page = 1);
    Task<ApiResult<UserDetailsViewModel>> GetUserDetailsAsync(string id);
    Task<ApiResult<EditUserViewModel>> GetUserForEditAsync(string id);
    Task<ApiResult<ApiMessageDto>> UpdateUserAsync(string id, EditUserViewModel model);
    Task<ApiResult<ApiMessageDto>> ChangeUserRoleAsync(string id, string newRole);
    Task<ApiResult<ApiMessageDto>> ActivateUserAsync(string id);
    Task<ApiResult<ApiMessageDto>> DeactivateUserAsync(string id);

    Task<ApiResult<ProfileViewModel>> GetProfileAsync();
    Task<ApiResult<AuthUserDto>> UpdateProfileAsync(ProfileViewModel model);
}

public class HelpDeskApiClient : IHelpDeskApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HelpDeskApiClient(HttpClient http, IHttpContextAccessor httpContextAccessor)
    {
        _http = http;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<ApiResult<AuthUserDto>> LoginAsync(string email, string password, bool rememberMe) =>
        SendAsync<AuthUserDto>(HttpMethod.Post, "/api/auth/login", new { email, password, rememberMe }, includeAuth: false);

    public Task<ApiResult<AuthUserDto>> RegisterAsync(string fullName, string email, string department, string password) =>
        SendAsync<AuthUserDto>(HttpMethod.Post, "/api/auth/register", new { fullName, email, department, password }, includeAuth: false);

    public Task<ApiResult<AuthUserDto>> ChangePasswordAsync(string currentPassword, string newPassword) =>
        SendAsync<AuthUserDto>(HttpMethod.Post, "/api/auth/change-password", new { currentPassword, newPassword });

    public Task<ApiResult<DashboardViewModel>> GetDashboardAsync() =>
        SendAsync<DashboardViewModel>(HttpMethod.Get, "/api/dashboard");

    public Task<ApiResult<CategoryIndexViewModel>> GetCategoriesAsync(string? search, DateTime? createdDate, int page = 1) =>
        SendAsync<CategoryIndexViewModel>(HttpMethod.Get, BuildUrl("/api/categories", new()
        {
            ["search"] = search,
            ["createdDate"] = createdDate?.ToString("yyyy-MM-dd"),
            ["page"] = page.ToString()
        }));

    public Task<ApiResult<IReadOnlyList<TicketCategory>>> GetAllCategoriesAsync() =>
        SendAsync<IReadOnlyList<TicketCategory>>(HttpMethod.Get, "/api/categories/all");

    public Task<ApiResult<CategoryDetailsViewModel>> GetCategoryDetailsAsync(int id) =>
        SendAsync<CategoryDetailsViewModel>(HttpMethod.Get, $"/api/categories/{id}");

    public Task<ApiResult<CategoryFormViewModel>> GetCategoryForEditAsync(int id) =>
        SendAsync<CategoryFormViewModel>(HttpMethod.Get, $"/api/categories/{id}/edit");

    public Task<ApiResult<ApiMessageDto>> CreateCategoryAsync(CategoryFormViewModel model) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, "/api/categories", model);

    public Task<ApiResult<ApiMessageDto>> UpdateCategoryAsync(int id, CategoryFormViewModel model) =>
        SendAsync<ApiMessageDto>(HttpMethod.Put, $"/api/categories/{id}", model);

    public Task<ApiResult<ApiMessageDto>> DeleteCategoryAsync(int id) =>
        SendAsync<ApiMessageDto>(HttpMethod.Delete, $"/api/categories/{id}");

    public Task<ApiResult<TicketIndexViewModel>> GetAllTicketsAsync(TicketFilterViewModel filter) =>
        SendAsync<TicketIndexViewModel>(HttpMethod.Get, BuildTicketFilterUrl("/api/tickets", filter));

    public Task<ApiResult<TicketIndexViewModel>> GetMyTicketsAsync(TicketFilterViewModel filter) =>
        SendAsync<TicketIndexViewModel>(HttpMethod.Get, BuildTicketFilterUrl("/api/tickets/my", filter));

    public Task<ApiResult<TicketDetailsViewModel>> GetTicketDetailsAsync(int id) =>
        SendAsync<TicketDetailsViewModel>(HttpMethod.Get, $"/api/tickets/{id}");

    public Task<ApiResult<EditTicketViewModel>> GetTicketForEditAsync(int id) =>
        SendAsync<EditTicketViewModel>(HttpMethod.Get, $"/api/tickets/{id}/edit");

    public Task<ApiResult<ApiMessageDto>> CreateTicketAsync(CreateTicketViewModel model) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, "/api/tickets", model);

    public Task<ApiResult<ApiMessageDto>> UpdateTicketAsync(int id, EditTicketViewModel model) =>
        SendAsync<ApiMessageDto>(HttpMethod.Put, $"/api/tickets/{id}", model);

    public Task<ApiResult<ApiMessageDto>> DeleteTicketAsync(int id) =>
        SendAsync<ApiMessageDto>(HttpMethod.Delete, $"/api/tickets/{id}");

    public Task<ApiResult<ApiMessageDto>> StartProgressAsync(int id, string? notes) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, $"/api/tickets/{id}/start-progress", new { notes });

    public Task<ApiResult<ApiMessageDto>> CloseTicketAsync(int id, string? notes) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, $"/api/tickets/{id}/close", new { notes });

    public Task<ApiResult<ApiMessageDto>> ReopenTicketAsync(int id, string reason) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, $"/api/tickets/{id}/reopen", new { ticketId = id, reason });

    public Task<ApiResult<ApiMessageDto>> ChangeTicketStatusAsync(int id, TicketStatus newStatus, string? notes) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, $"/api/tickets/{id}/status", new { newStatus, notes });

    public Task<ApiResult<AssignmentIndexViewModel>> GetAssignmentsAsync(string? search, string? assignmentState, int? categoryId, TicketPriority? priority, TicketStatus? status, int page = 1) =>
        SendAsync<AssignmentIndexViewModel>(HttpMethod.Get, BuildUrl("/api/assignments", new()
        {
            ["search"] = search,
            ["assignmentState"] = assignmentState,
            ["categoryId"] = categoryId?.ToString(),
            ["priority"] = priority?.ToString(),
            ["status"] = status?.ToString(),
            ["page"] = page.ToString()
        }));

    public Task<ApiResult<AssignedTicketsViewModel>> GetAssignedTicketsAsync(string? search, int? categoryId, TicketPriority? priority, TicketStatus? status, int page = 1) =>
        SendAsync<AssignedTicketsViewModel>(HttpMethod.Get, BuildUrl("/api/assignments/assigned", new()
        {
            ["search"] = search,
            ["categoryId"] = categoryId?.ToString(),
            ["priority"] = priority?.ToString(),
            ["status"] = status?.ToString(),
            ["page"] = page.ToString()
        }));

    public Task<ApiResult<AssignTicketViewModel>> GetAssignFormAsync(int ticketId) =>
        SendAsync<AssignTicketViewModel>(HttpMethod.Get, $"/api/assignments/form/{ticketId}");

    public Task<ApiResult<ApiMessageDto>> AssignTicketAsync(int ticketId, string technicianId, string? notes) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, "/api/assignments", new { ticketId, technicianId, notes });

    public Task<ApiResult<PriorityIndexViewModel>> GetPrioritiesAsync(string? search, TicketPriority? priority, TicketStatus? status, int? categoryId, string sortBy, int page = 1) =>
        SendAsync<PriorityIndexViewModel>(HttpMethod.Get, BuildUrl("/api/priorities", new()
        {
            ["search"] = search,
            ["priority"] = priority?.ToString(),
            ["status"] = status?.ToString(),
            ["categoryId"] = categoryId?.ToString(),
            ["sortBy"] = sortBy,
            ["page"] = page.ToString()
        }));

    public Task<ApiResult<ApiMessageDto>> UpdatePriorityAsync(UpdatePriorityInputModel model) =>
        SendAsync<ApiMessageDto>(HttpMethod.Put, "/api/priorities", model);

    public Task<ApiResult<ResolutionHistoryIndexViewModel>> GetResolutionHistoryAsync(ResolutionFilterViewModel filter) =>
        SendAsync<ResolutionHistoryIndexViewModel>(HttpMethod.Get, BuildUrl("/api/history", new()
        {
            ["Search"] = filter.Search,
            ["CategoryId"] = filter.CategoryId?.ToString(),
            ["ResolvedById"] = filter.ResolvedById,
            ["DateFrom"] = filter.DateFrom?.ToString("yyyy-MM-dd"),
            ["DateTo"] = filter.DateTo?.ToString("yyyy-MM-dd"),
            ["Status"] = filter.Status?.ToString(),
            ["Page"] = filter.Page.ToString()
        }));

    public Task<ApiResult<ResolveTicketViewModel>> GetResolveFormAsync(int ticketId) =>
        SendAsync<ResolveTicketViewModel>(HttpMethod.Get, $"/api/history/resolve/{ticketId}");

    public Task<ApiResult<ApiMessageDto>> ResolveTicketAsync(ResolveTicketViewModel model) =>
        SendAsync<ApiMessageDto>(HttpMethod.Post, "/api/history/resolve", model);

    public Task<ApiResult<ResolutionDetailsViewModel>> GetResolutionDetailsAsync(int id) =>
        SendAsync<ResolutionDetailsViewModel>(HttpMethod.Get, $"/api/history/resolutions/{id}");

    public Task<ApiResult<UserManagementIndexViewModel>> GetUsersAsync(string? search, string? roleFilter, string? statusFilter, int page = 1) =>
        SendAsync<UserManagementIndexViewModel>(HttpMethod.Get, BuildUrl("/api/users", new()
        {
            ["search"] = search,
            ["roleFilter"] = roleFilter,
            ["statusFilter"] = statusFilter,
            ["page"] = page.ToString()
        }));

    public Task<ApiResult<UserDetailsViewModel>> GetUserDetailsAsync(string id) =>
        SendAsync<UserDetailsViewModel>(HttpMethod.Get, $"/api/users/{Uri.EscapeDataString(id)}");

    public Task<ApiResult<EditUserViewModel>> GetUserForEditAsync(string id) =>
        SendAsync<EditUserViewModel>(HttpMethod.Get, $"/api/users/{Uri.EscapeDataString(id)}/edit");

    public Task<ApiResult<ApiMessageDto>> UpdateUserAsync(string id, EditUserViewModel model) =>
        SendAsync<ApiMessageDto>(HttpMethod.Put, $"/api/users/{Uri.EscapeDataString(id)}", model);

    public Task<ApiResult<ApiMessageDto>> ChangeUserRoleAsync(string id, string newRole) =>
        SendAsync<ApiMessageDto>(HttpMethod.Put, $"/api/users/{Uri.EscapeDataString(id)}/role", new { newRole });

    public Task<ApiResult<ApiMessageDto>> ActivateUserAsync(string id) =>
        SendAsync<ApiMessageDto>(HttpMethod.Put, $"/api/users/{Uri.EscapeDataString(id)}/activate", new { });

    public Task<ApiResult<ApiMessageDto>> DeactivateUserAsync(string id) =>
        SendAsync<ApiMessageDto>(HttpMethod.Put, $"/api/users/{Uri.EscapeDataString(id)}/deactivate", new { });

    public Task<ApiResult<ProfileViewModel>> GetProfileAsync() =>
        SendAsync<ProfileViewModel>(HttpMethod.Get, "/api/profile");

    public Task<ApiResult<AuthUserDto>> UpdateProfileAsync(ProfileViewModel model) =>
        SendAsync<AuthUserDto>(HttpMethod.Put, "/api/profile", model);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string relativeUrl, object? body = null, bool includeAuth = true)
    {
        using var request = new HttpRequestMessage(method, relativeUrl);

        if (includeAuth)
        {
            var token = _httpContextAccessor.HttpContext?.User.FindFirst("ApiToken")?.Value;
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var response = await _http.SendAsync(request);
        var isDeactivated = response.Headers.TryGetValues("X-Account-Status", out var vals)
                            && vals.Any(v => string.Equals(v, "Deactivated", StringComparison.OrdinalIgnoreCase));

        if (response.IsSuccessStatusCode)
        {
            if (typeof(T) == typeof(ApiMessageDto))
            {
                var msgDto = await SafeReadAsync<ApiMessageDto>(response);
                return new ApiResult<T>
                {
                    Succeeded = true,
                    StatusCode = response.StatusCode,
                    Data = (T?)(object?)msgDto,
                    Message = msgDto?.Message
                };
            }

            var data = await SafeReadAsync<T>(response);
            return new ApiResult<T>
            {
                Succeeded = true,
                StatusCode = response.StatusCode,
                Data = data
            };
        }

        var errorPayload = await SafeReadAsync<ApiMessageDto>(response);
        return new ApiResult<T>
        {
            Succeeded = false,
            StatusCode = response.StatusCode,
            Message = errorPayload?.Message ?? "Unable to complete the request.",
            IsDeactivated = isDeactivated
        };
    }

    private static async Task<T?> SafeReadAsync<T>(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
        }
        catch
        {
            return default;
        }
    }

    private static string BuildTicketFilterUrl(string basePath, TicketFilterViewModel filter) =>
        BuildUrl(basePath, new()
        {
            ["Search"] = filter.Search,
            ["CategoryId"] = filter.CategoryId?.ToString(),
            ["Priority"] = filter.Priority?.ToString(),
            ["Status"] = filter.Status?.ToString(),
            ["TechnicianId"] = filter.TechnicianId,
            ["CreatedDate"] = filter.CreatedDate?.ToString("yyyy-MM-dd"),
            ["SortBy"] = filter.SortBy,
            ["Page"] = filter.Page.ToString()
        });

    private static string BuildUrl(string basePath, Dictionary<string, string?> queryParams)
    {
        var nonEmpty = queryParams
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        return nonEmpty.Count == 0 ? basePath : QueryHelpers.AddQueryString(basePath, nonEmpty);
    }
}

