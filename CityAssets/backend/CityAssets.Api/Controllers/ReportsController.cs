using CityAssets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

[Route("api/reports")]
[Authorize(Roles = "Admin")]
public class ReportsController : ApiControllerBase
{
    private readonly MaintenanceReportService _service;

    public ReportsController(MaintenanceReportService service)
    {
        _service = service;
    }

    [HttpGet("maintenance")]
    public async Task<IActionResult> Export(
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] string format = "pdf")
    {
        if (!from.HasValue || !to.HasValue || from >= to)
            return BadRequest("A valid from/to date range is required.");

        if (string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase))
        {
            var xlsx = await _service.ExportExcelAsync(
                from.Value.UtcDateTime, to.Value.UtcDateTime);

            return File(
                xlsx,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "maintenance-report.xlsx");
        }

        if (!string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Format must be pdf or xlsx.");

        var pdf = await _service.ExportAsync(
            from.Value.UtcDateTime, to.Value.UtcDateTime);

        return File(pdf, "application/pdf", "maintenance-report.pdf");
    }
}