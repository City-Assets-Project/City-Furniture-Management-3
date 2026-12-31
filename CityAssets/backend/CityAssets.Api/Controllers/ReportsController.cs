using CityAssets.Api.DTOs.Operations;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>FR-26 to FR-28: maintenance reports (Admin). The period is the date the orders were created.</summary>
[Route("api/reports")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class ReportsController(IReportService service) : ApiControllerBase
{
    /// <summary>Totals, repair time and cost by status, priority, district, asset type, technician and month.</summary>
    /// <response code="400">The start date is after the end date.</response>
    [HttpGet("maintenance")]
    public async Task<ActionResult<MaintenanceReportDto>> Maintenance([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await service.MaintenanceAsync(query, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }

    /// <summary>The same work orders as a CSV file for Excel.</summary>
    [HttpGet("work-orders.csv")]
    [Produces("text/csv")]
    public async Task<IActionResult> WorkOrdersCsv([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await service.WorkOrdersCsvAsync(query, ct);
        return result.IsSuccess ? File(result.Value!, "text/csv", "work-orders.csv") : ServiceProblem(result);
    }

    /// <summary>Download a PDF of work orders created in the selected period.</summary>
    [HttpGet("work-orders.pdf")]
    [Produces("application/pdf")]
    public async Task<IActionResult> WorkOrdersPdf([FromQuery] ReportQuery query, CancellationToken ct)
    {
        var result = await service.WorkOrdersPdfAsync(query, ct);
        return result.IsSuccess ? File(result.Value!, "application/pdf", "work-orders.pdf") : ServiceProblem(result);
    }
}
