using CityAssets.Api.DTOs.AssetTypes;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-07: asset types. Every logged-in user can read them (map and list filters); only the Admin changes them.</summary>
[Route("api/asset-types")]
[Authorize]
public class AssetTypesController : ApiControllerBase
{
    private readonly IAssetTypeService _service;

    public AssetTypesController(IAssetTypeService service)
    {
        _service = service;
    }

    /// <summary>All asset types, sorted by name, with how many assets use each one.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<AssetTypeDto>), StatusCodes.Status200OK)]
    public Task<List<AssetTypeDto>> GetAll(CancellationToken ct) => _service.GetAllAsync(ct);

    /// <summary>One asset type.</summary>
    /// <response code="404">No asset type with this id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AssetTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetTypeDto>> GetById(int id, CancellationToken ct)
    {
        var type = await _service.GetByIdAsync(id, ct);
        return type is null ? NotFound() : Ok(type);
    }

    /// <summary>Create an asset type (Admin).</summary>
    /// <response code="201">The new asset type.</response>
    /// <response code="400">Missing or invalid name, prefix or icon.</response>
    /// <response code="403">Not an Admin.</response>
    /// <response code="409">The name or the prefix is already used.</response>
    [HttpPost]
    [Audit("AssetTypeCreated", "AssetType")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(AssetTypeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetTypeDto>> Create(AssetTypeRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : ServiceProblem(result);
    }

    /// <summary>Edit an asset type (Admin). The prefix cannot change while assets use the type.</summary>
    /// <response code="200">The updated asset type.</response>
    /// <response code="404">No asset type with this id.</response>
    /// <response code="409">Duplicate name or prefix, or a prefix change on a type that has assets.</response>
    [HttpPut("{id:int}")]
    [Audit("AssetTypeUpdated", "AssetType")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(AssetTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AssetTypeDto>> Update(int id, AssetTypeRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>Delete an asset type (Admin). Only possible when no asset uses it.</summary>
    /// <response code="204">Deleted.</response>
    /// <response code="404">No asset type with this id.</response>
    /// <response code="409">Assets use this type.</response>
    [HttpDelete("{id:int}")]
    [Audit("AssetTypeDeleted", "AssetType")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await _service.DeleteAsync(id, ct);
        return result.IsSuccess ? NoContent() : ServiceProblem(result);
    }
}
