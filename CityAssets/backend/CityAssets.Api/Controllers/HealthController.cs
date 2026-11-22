using Microsoft.AspNetCore.Mvc;
namespace CityAssets.Api.Controllers;
[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase { [HttpGet] public IActionResult Get() => Ok(new { status = "starter-ready" }); }
