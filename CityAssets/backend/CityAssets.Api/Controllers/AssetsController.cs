using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Assets;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-10 to FR-14: assets. Every logged-in user can read them; only the Admin creates, edits and retires them.</summary>
[Route("api/assets")]
[Authorize]
public class AssetsController : ApiControllerBase
{
    private readonly IAssetService _service;

    public AssetsController(IAssetService service)
    {
        _service = service;
    }

    /// <summary>One page of assets, with search, filters and sorting. Removed assets are left out unless status=Removed.</summary>
    /// <response code="400">An invalid filter, sort or page value.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AssetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<PagedResult<AssetDto>> List([FromQuery] AssetQuery query, CancellationToken ct) =>
        _service.ListAsync(query, ct);

    /// <summary>Markers for the visible area of the map (FR-12). Removed assets are left out. Uses the same filters as the list.</summary>
    /// <response code="400">A missing or invalid bound, or a min value greater than its max.</response>
    [HttpGet("map")]
    [ProducesResponseType(typeof(List<AssetMarkerDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<AssetMarkerDto>>> Map([FromQuery] AssetMapQuery query, CancellationToken ct)
    {
        var result = await _service.GetMapAsync(query, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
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
    [Audit("AssetCreated", "Asset")]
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

    /// <summary>Edit an asset (Admin). The code and the asset type cannot change, and a removed asset cannot be edited.</summary>
    /// <response code="200">The updated asset.</response>
    /// <response code="400">Invalid data, a different asset type, or the asset is removed.</response>
    /// <response code="403">Not an Admin.</response>
    /// <response code="404">No asset with this id.</response>
    [HttpPut("{id:int}")]
    [Audit("AssetUpdated", "Asset")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(AssetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetDto>> Update(int id, AssetRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>Retire an asset (Admin): its status becomes Removed, which is final. The history stays. An asset under maintenance cannot be retired.</summary>
    /// <response code="200">The removed asset.</response>
    /// <response code="400">Already removed, or still under maintenance.</response>
    /// <response code="403">Not an Admin.</response>
    /// <response code="404">No asset with this id.</response>
    [HttpPost("{id:int}/retire")]
    [Audit("AssetRetired", "Asset")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(AssetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetDto>> Retire(int id, CancellationToken ct)
    {
        var result = await _service.RetireAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }
}