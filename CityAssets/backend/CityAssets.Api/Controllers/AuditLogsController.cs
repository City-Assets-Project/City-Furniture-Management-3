using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>Who changed what and when (Admin). Read only.</summary>
[Route("api/audit-logs")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class AuditLogsController(IAuditLogService service) : ApiControllerBase
{
    /// <summary>One page of the audit log, newest first.</summary>
    [HttpGet]
    public Task<PagedResult<AuditLogDto>> List([FromQuery] AuditLogQuery query, CancellationToken ct) => service.ListAsync(query, ct);
}
