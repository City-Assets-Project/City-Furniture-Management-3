using CityAssets.Api.DTOs.Assets;
using CityAssets.Api.DTOs.AssetTypes;
using CityAssets.Api.DTOs.Districts;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Api.DTOs.Users;
using CityAssets.Api.DTOs.WorkOrders;
using CityAssets.Core.Entities;
using CityAssets.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace CityAssets.Api.Security;

/// <summary>
/// Put [Audit("AssetRetired", "Asset")] on an action that changes data. When the action succeeds (2xx),
/// one row is added to the audit log with the logged-in user, the record id and a short description.
/// The change is already saved at that point, so a failed log entry is reported in the server log and does not fail the request.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AuditAttribute(string action, string entityName) : Attribute, IAsyncActionFilter
{
    private const int MaxDetails = 2000;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        if (executed.Exception is not null || (executed.Result as IStatusCodeActionResult)?.StatusCode is >= 400) return;

        var (createdId, details) = Describe((executed.Result as ObjectResult)?.Value);
        var id = int.TryParse(context.RouteData.Values["id"]?.ToString(), out var routeId) ? routeId : createdId;
        var services = context.HttpContext.RequestServices;
        try
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AuditLogs.Add(new AuditLog
            {
                UserId = context.HttpContext.User.GetUserId(), Action = action, EntityName = entityName, EntityId = id,
                Details = details?.Length > MaxDetails ? details[..MaxDetails] : details,
            });
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            services.GetRequiredService<ILogger<AuditAttribute>>().LogError(ex, "Audit entry {Action} for {Entity} {Id} was not saved.", action, entityName, id);
        }
    }

    // Only names and codes: never phone numbers, emails or passwords.
    private static (int Id, string? Details) Describe(object? value) => value switch
    {
        AssetDto a => (a.Id, $"{a.Code}, {a.Street}, {a.DistrictName}"),
        AssetTypeDto t => (t.Id, $"{t.Name} ({t.Prefix})"),
        DistrictDto d => (d.Id, d.Name),
        UserDto u => (u.Id, $"{u.FullName}, {u.Role}{(u.DistrictName is null ? "" : $", {u.DistrictName}")}"),
        WorkOrderDto w => (w.Id, $"{w.Title}, {w.AssetCode}{(w.TechnicianName is null ? "" : $", {w.TechnicianName}")}"),
        CitizenReportDto r => (r.Id, r.WorkOrderId is null ? r.AssetCode : $"Work order {r.WorkOrderId}, {r.AssetCode}"),
        IEnumerable<SpecialtyDto> list => (0, string.Join(", ", list.Select(s => s.Name)) is { Length: > 0 } names ? names : "No specialties"),
        _ => (0, null),
    };
}
