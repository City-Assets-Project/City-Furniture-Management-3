using CityAssets.Api.DTOs.Auth;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>FR-02: log in with email and password and receive a JWT.</summary>
    /// <remarks>Demo logins are listed in the README, e.g. admin@cityassets.local / Admin@123.</remarks>
    /// <response code="200">The token, its expiry time (UTC) and the logged-in user.</response>
    /// <response code="400">Email or password missing or not valid.</response>
    /// <response code="401">Wrong email or password.</response>
    /// <response code="403">The account is deactivated.</response>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await _authService.LoginAsync(request, ct);

        return result.Status switch
        {
            LoginStatus.Success => Ok(result.Response),
            LoginStatus.Deactivated => Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Account deactivated",
                detail: "This account has been deactivated. Contact an administrator."),
            _ => Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Login failed",
                detail: "Invalid email or password."),
        };
    }

    /// <summary>The logged-in user, read from the database (not only from the token).</summary>
    /// <response code="200">The current user.</response>
    /// <response code="401">No token, or the token is invalid or expired.</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserDto>> Me(CancellationToken ct)
    {
        var user = await _authService.GetCurrentUserAsync(User.GetUserId(), ct);
        return user is null ? Unauthorized() : Ok(user);
    }
}
