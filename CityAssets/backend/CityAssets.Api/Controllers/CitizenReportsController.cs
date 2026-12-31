using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Api.Security;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CityAssets.Api.Controllers;

/// <summary>Damage reports sent by citizens, reviewed by the Admin.</summary>
[Route("api/citizen-reports")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class CitizenReportsController(ICitizenReportService service) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpGet("public/assets/{code}")]
    public async Task<ActionResult<ReportAssetDto>> FindReportAsset(string code, CancellationToken ct)
    {
        var result = await service.FindReportAssetAsync(code, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    [AllowAnonymous]
    [HttpPost("public")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaintenancePhotoStore.MaxBytes + 64 * 1024)]
    [EnableRateLimiting("citizen-reports")]
    public async Task<ActionResult<CitizenReportReceipt>> Submit([FromForm] SubmitCitizenReportRequest request, CancellationToken ct)
    {
        var result = await service.SubmitAsync(request, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : ServiceProblem(result);
    }

    /// <summary>One page of reports, newest first. The sender's IP address is never returned.</summary>
    [HttpGet]
    public Task<PagedResult<CitizenReportDto>> List([FromQuery] CitizenReportQuery query, CancellationToken ct) => service.ListAsync(query, ct);

    /// <summary>Create a work order from a new report. The asset goes under maintenance.</summary>
    /// <response code="400">The report is not new, no asset was chosen, or the due date is in the past.</response>
    /// <response code="409">The asset already has an open work order.</response>
    [HttpPost("{id:int}/convert")]
    [Audit("CitizenReportConverted", "CitizenReport")]
    public async Task<ActionResult<CitizenReportDto>> Convert(int id, ConvertCitizenReportRequest request, CancellationToken ct)
    {
        var result = await service.ConvertAsync(id, request, User.GetUserId(), ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>Dismiss a new report. This is final.</summary>
    [HttpPatch("{id:int}/dismiss")]
    [Audit("CitizenReportDismissed", "CitizenReport")]
    public async Task<ActionResult<CitizenReportDto>> Dismiss(int id, CancellationToken ct)
    {
        var result = await service.DismissAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }
}
