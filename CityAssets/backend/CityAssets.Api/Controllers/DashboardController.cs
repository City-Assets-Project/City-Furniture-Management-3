using CityAssets.Api.Security;
using CityAssets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

[Route("api/dashboard")]
[Authorize(Roles = "Admin,Inspector,Technician")]
public class DashboardController : ApiControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        return Ok(await _dashboardService.GetSummaryAsync(
            User.GetUserId()));
    }

    [HttpGet("monthly")]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> Monthly()
    {
        return Ok(await _dashboardService.GetMonthlyAsync(
            User.GetUserId()));
    }

    [HttpGet("damaged-by-district")]
    [Authorize(Roles = "Admin,Inspector")]
    public async Task<IActionResult> DamagedByDistrict()
    {
        return Ok(await _dashboardService.GetDamagedByDistrictAsync(
            User.GetUserId()));
    }
}