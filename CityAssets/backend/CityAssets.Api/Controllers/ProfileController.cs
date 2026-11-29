using CityAssets.Api.DTOs.Auth;
using CityAssets.Api.DTOs.Profile;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-05: the logged-in user's own profile. Every role can use it.</summary>
[Route("api/profile")]
[Authorize]
public class ProfileController : ApiControllerBase
{
    private readonly IProfileService _profileService;
    private readonly IAuthService _authService;

    public ProfileController(IProfileService profileService, IAuthService authService)
    {
        _profileService = profileService;
        _authService = authService;
    }

    /// <summary>Your profile.</summary>
    /// <response code="200">The logged-in user.</response>
    [HttpGet]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentUserDto>> Get(CancellationToken ct)
    {
        var user = await _authService.GetCurrentUserAsync(User.GetUserId(), ct);
        return user is null ? Unauthorized() : Ok(user);
    }

    /// <summary>Edit your full name and phone number.</summary>
    /// <response code="200">The updated profile.</response>
    /// <response code="400">Missing name, or a phone number that is not valid.</response>
    [HttpPut]
    [ProducesResponseType(typeof(CurrentUserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CurrentUserDto>> Update(UpdateProfileRequest request, CancellationToken ct)
    {
        var result = await _profileService.UpdateAsync(User.GetUserId(), request, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>Change your password. The current password is required.</summary>
    /// <response code="204">Password changed. Use the new password next time you log in.</response>
    /// <response code="400">Wrong current password, a weak new password, the same password, or a confirmation that does not match.</response>
    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken ct)
    {
        var result = await _profileService.ChangePasswordAsync(User.GetUserId(), request, ct);
        return result.IsSuccess ? NoContent() : ServiceProblem(result);
    }
}
