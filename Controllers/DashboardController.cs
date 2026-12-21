
using HospitalSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalSystem.Controllers;

[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    // GET: /Dashboard
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dashboard = await _dashboardService.GetDashboardAsync();

        return View(dashboard);
    }
}
