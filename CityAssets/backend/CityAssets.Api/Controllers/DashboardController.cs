using CityAssets.Api.DTOs.Operations;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-25: the home page of every role.</summary>
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController(IDashboardService service) : ApiControllerBase
{
    /// <summary>Admin: the whole city. Inspector: their district. Technician: their own work orders.</summary>
    [HttpGet]
    public Task<DashboardDto> Get(CancellationToken ct) => service.GetAsync(User.GetUserId(), User.GetRole(), ct);
}
