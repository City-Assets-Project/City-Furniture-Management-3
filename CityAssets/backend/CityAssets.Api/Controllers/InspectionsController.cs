using CityAssets.Api.DTOs.Inspections;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

[Route("api/inspections")]
[Authorize(Roles = RoleNames.Admin + "," + RoleNames.Inspector + "," + RoleNames.Technician)]
public sealed class InspectionsController(IInspectionService service, MaintenancePhotoStore photos) : ApiControllerBase
{
    /// <summary>FR-15: resolve a scanned asset code. Unknown and retired assets produce clear errors.</summary>
    [HttpGet("scan/{code}")]
    public async Task<ActionResult<InspectionAssetDto>> Scan(string code, CancellationToken ct)
    {
        var result = await service.ScanAsync(code, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-15: look up an asset when arriving from Person 2's map or asset detail page.</summary>
    [HttpGet("assets/{id:int}")]
    public async Task<ActionResult<InspectionAssetDto>> Asset(int id, CancellationToken ct)
    {
        var result = await service.AssetAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-15/19: upload a maintenance photo (JPEG/PNG, up to 5 MB).</summary>
    [HttpPost("photos")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken ct)
    {
        var result = await photos.SaveAsync(file, ct);
        return result.IsSuccess ? Ok(new { photoUrl = result.Value }) : ServiceProblem(result);
    }

    /// <summary>FR-15/16: record an inspection and update asset rating and last inspection date atomically.</summary>
    [HttpPost]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Inspector)]
    public async Task<ActionResult<InspectionDto>> Create(CreateInspectionRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, User.GetUserId(), User.GetRole(), ct);
        if (!result.IsSuccess) return ServiceProblem(result);
        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InspectionDto>> GetById(int id, CancellationToken ct)
    {
        var result = await service.GetAsync(id, User.GetUserId(), User.GetRole(), ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-13/15: history for the asset detail screen.</summary>
    [HttpGet("asset/{assetId:int}")]
    public async Task<ActionResult<List<InspectionDto>>> History(int assetId, CancellationToken ct)
    {
        var result = await service.HistoryAsync(assetId, User.GetUserId(), User.GetRole(), ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>FR-17: inspections eligible for a new work order; inspectors see only their own.</summary>
    [HttpGet("eligible")]
    [Authorize(Roles = RoleNames.Admin + "," + RoleNames.Inspector)]
    public Task<List<InspectionDto>> Eligible(CancellationToken ct) =>
        service.EligibleAsync(User.GetUserId(), User.GetRole(), ct);
}
