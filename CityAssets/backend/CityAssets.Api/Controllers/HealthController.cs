using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

[ApiController]
[Route("api/health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    /// <summary>Checks that the API is running. No login needed.</summary>
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok" });
}
