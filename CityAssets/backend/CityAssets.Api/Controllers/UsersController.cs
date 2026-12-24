using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Users;
using CityAssets.Api.Security;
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
    private readonly ISpecialtyService _specialtyService;

    public UsersController(IUserService userService, ISpecialtyService specialtyService)
    {
        _userService = userService;
        _specialtyService = specialtyService;
    }

    /// <summary>FR-09: the asset types a technician can repair.</summary>
    /// <response code="200">The technician's specialties, sorted by name.</response>
    /// <response code="400">The user is not a technician.</response>
    /// <response code="404">No user with this id.</response>
    [HttpGet("{id:int}/specialties")]
    [ProducesResponseType(typeof(List<SpecialtyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<SpecialtyDto>>> GetSpecialties(int id, CancellationToken ct)
    {
        var result = await _specialtyService.GetAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-09: set a technician's specialties. The list replaces the current one.</summary>
    /// <remarks>Example body: {"assetTypeIds": [1, 3, 6]}</remarks>
    /// <response code="200">The new list of specialties.</response>
    /// <response code="400">The user is not a technician, or an asset type id does not exist.</response>
    /// <response code="404">No user with this id.</response>
    /// <response code="409">Removing a type the technician has assigned or in-progress work orders on.</response>
    [HttpPut("{id:int}/specialties")]
    [Audit("SpecialtiesChanged", "User")]
    [ProducesResponseType(typeof(List<SpecialtyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<List<SpecialtyDto>>> SetSpecialties(int id, SetSpecialtiesRequest request, CancellationToken ct)
    {
        var result = await _specialtyService.SetAsync(id, request, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-01: create a staff account.</summary>
    /// <response code="201">The new user. The Location header points to GET /api/users/{id}.</response>
    /// <response code="400">Missing or invalid data, unknown role or district, or an inspector without a district.</response>
    /// <response code="401">Not logged in.</response>
    /// <response code="403">Logged in, but not an Admin.</response>
    /// <response code="409">The email is already used.</response>
    [HttpPost]
    [Audit("UserCreated", "User")]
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

    /// <summary>FR-06: list and search users, sorted by name. Server-side paging.</summary>
    /// <remarks>Example: GET /api/users?search=omar&amp;role=Inspector&amp;isActive=true&amp;page=1&amp;pageSize=20</remarks>
    /// <response code="200">One page of users and the total count.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UserDto>), StatusCodes.Status200OK)]
    public Task<PagedResult<UserDto>> List([FromQuery] UserQuery query, CancellationToken ct) =>
        _userService.ListAsync(query, ct);

    /// <summary>FR-06: change a user's role.</summary>
    /// <response code="200">The updated user. Their old token stops working; they must log in again.</response>
    /// <response code="400">Unknown role, an inspector without a district, or your own account.</response>
    /// <response code="404">No user with this id.</response>
    /// <response code="409">A technician who still has assigned or in-progress work orders.</response>
    [HttpPut("{id:int}/role")]
    [Audit("RoleChanged", "User")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> ChangeRole(int id, ChangeRoleRequest request, CancellationToken ct)
    {
        var result = await _userService.ChangeRoleAsync(id, request, User.GetUserId(), ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-06: deactivate ({"isActive": false}) or reactivate ({"isActive": true}) an account.</summary>
    /// <response code="200">The updated user. A deactivated user cannot log in, and their old token stops working.</response>
    /// <response code="400">Deactivating your own account.</response>
    /// <response code="404">No user with this id.</response>
    [HttpPut("{id:int}/status")]
    [Audit("AccountStatusChanged", "User")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> ChangeStatus(int id, ChangeStatusRequest request, CancellationToken ct)
    {
        var result = await _userService.SetActiveAsync(id, request.IsActive!.Value, User.GetUserId(), ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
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
