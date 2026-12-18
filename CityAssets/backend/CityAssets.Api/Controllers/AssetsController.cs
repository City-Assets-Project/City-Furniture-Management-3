using CityAssets.Api.DTOs.Assets;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-10: assets. Every logged-in user can read them; only the Admin creates and changes them.</summary>
[Route("api/assets")]
[Authorize]
public class AssetsController : ApiControllerBase
{
    private readonly IAssetService _service;

    public AssetsController(IAssetService service)
    {
        _service = service;
    }

    /// <summary>One asset with its type and district.</summary>
    /// <response code="404">No asset with this id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AssetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetDto>> GetById(int id, CancellationToken ct)
    {
        var asset = await _service.GetByIdAsync(id, ct);
        return asset is null ? NotFound() : Ok(asset);
    }

    /// <summary>Create an asset (Admin). The system generates the code, for example BEN-000123.</summary>
    /// <response code="201">The new asset.</response>
    /// <response code="400">Invalid data, or the type or district does not exist.</response>
    /// <response code="403">Not an Admin.</response>
    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(AssetDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetDto>> Create(AssetRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : ServiceProblem(result);
    }
}