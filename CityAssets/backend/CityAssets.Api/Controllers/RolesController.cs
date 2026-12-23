using CityAssets.Api.DTOs.Users;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

[Route("api/roles")]
[Authorize(Roles = RoleNames.Admin)]
public class RolesController : ApiControllerBase
{
    private readonly IUserService _userService;

    public RolesController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>The three roles, for the role drop-down on the user forms.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<RoleDto>), StatusCodes.Status200OK)]
    public Task<List<RoleDto>> GetAll(CancellationToken ct) => _userService.GetRolesAsync(ct);
}
