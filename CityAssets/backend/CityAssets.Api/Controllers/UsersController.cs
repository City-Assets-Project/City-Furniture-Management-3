using CityAssets.Api.DTOs.Users;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>Staff accounts. Admin only: there is no public sign-up (brief section 2).</summary>
[Route("api/users")]
[Authorize(Roles = RoleNames.Admin)]
public class UsersController : ApiControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>FR-01: create a staff account.</summary>
    /// <response code="201">The new user. The Location header points to GET /api/users/{id}.</response>
    /// <response code="400">Missing or invalid data, unknown role or district, or an inspector without a district.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in, but not an Admin.</response>
    /// <response code="409">The email is already used.</response>
    [HttpPost]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var result = await _userService.CreateAsync(request, ct);
        if (!result.IsSuccess)
        {
            return ServiceProblem(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    /// <summary>One user by id.</summary>
    /// <response code="200">The user.</response>
    /// <response code="404">No user with this id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetById(int id, CancellationToken ct)
    {
        var user = await _userService.GetByIdAsync(id, ct);
        return user is null ? NotFound() : Ok(user);
    }
}
