using ITHelpDesk.Frontend.ApiServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.Frontend.Controllers;

[Authorize]
public class DashboardController : FrontendControllerBase
{
    private readonly IHelpDeskApiClient _api;

    public DashboardController(IHelpDeskApiClient api)
    {
        _api = api;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var result = await _api.GetDashboardAsync();
        if (!result.Succeeded || result.Data is null)
        {
            return await HandleFailureAsync(result, () => RedirectToAction("Index", "Home"));
        }

        return View(result.Data);
    }
}

