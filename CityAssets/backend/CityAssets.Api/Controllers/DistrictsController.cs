using CityAssets.Api.DTOs.Districts;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-08: districts. Every logged-in user can read them (filters, user forms); only the Admin changes them.</summary>
[Route("api/districts")]
[Authorize]
public class DistrictsController : ApiControllerBase
{
    private readonly IDistrictService _service;

    public DistrictsController(IDistrictService service)
    {
        _service = service;
    }

    /// <summary>All districts, sorted by name, with how many assets and users use each one.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<DistrictDto>), StatusCodes.Status200OK)]
    public Task<List<DistrictDto>> GetAll(CancellationToken ct) => _service.GetAllAsync(ct);

    /// <summary>One district.</summary>
    /// <response code="404">No district with this id.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(DistrictDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DistrictDto>> GetById(int id, CancellationToken ct)
    {
        var district = await _service.GetByIdAsync(id, ct);
        return district is null ? NotFound() : Ok(district);
    }

    /// <summary>Create a district (Admin).</summary>
    /// <response code="201">The new district.</response>
    /// <response code="400">Missing name.</response>
    /// <response code="403">Not an Admin.</response>
    /// <response code="409">The name is already used.</response>
    [HttpPost]
    [Audit("DistrictCreated", "District")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(DistrictDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DistrictDto>> Create(DistrictRequest request, CancellationToken ct)
    {
        var result = await _service.CreateAsync(request, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : ServiceProblem(result);
    }

    /// <summary>Rename a district (Admin).</summary>
    /// <response code="200">The updated district.</response>
    /// <response code="404">No district with this id.</response>
    /// <response code="409">The name is already used.</response>
    [HttpPut("{id:int}")]
    [Audit("DistrictUpdated", "District")]
    [Authorize(Roles = RoleNames.Admin)]
    [ProducesResponseType(typeof(DistrictDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DistrictDto>> Update(int id, DistrictRequest request, CancellationToken ct)
    {
        var result = await _service.UpdateAsync(id, request, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>Delete a district (Admin). Only possible when no asset and no user uses it.</summary>
    /// <response code="204">Deleted.</response>
    /// <response code="404">No district with this id.</response>
    /// <response code="409">Assets or users use this district.</response>
    [HttpDelete("{id:int}")]
    [Audit("DistrictDeleted", "District")]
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
