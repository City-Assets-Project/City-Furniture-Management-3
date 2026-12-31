using System.Linq.Expressions;
using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface ICitizenReportService
{
    Task<PagedResult<CitizenReportDto>> ListAsync(CitizenReportQuery query, CancellationToken ct);
    Task<ServiceResult<ReportAssetDto>> FindReportAssetAsync(string code, CancellationToken ct);
    Task<ServiceResult<CitizenReportReceipt>> SubmitAsync(SubmitCitizenReportRequest request, string? submitterIp, CancellationToken ct);
    Task<ServiceResult<CitizenReportDto>> ConvertAsync(int id, ConvertCitizenReportRequest request, int adminId, CancellationToken ct);
    Task<ServiceResult<CitizenReportDto>> DismissAsync(int id, CancellationToken ct);
}

/// <summary>Admin side of the citizen reports: New becomes Converted (a work order is created) or Dismissed. Both are final.</summary>
public sealed class CitizenReportService(AppDbContext db, MaintenanceNotificationEvents events,
    IAssetScanService scan, MaintenancePhotoStore photos) : ICitizenReportService
{
    private static readonly Expression<Func<CitizenReport, CitizenReportDto>> ToDto = r => new CitizenReportDto(
        r.Id, r.AssetId, r.Asset == null ? null : r.Asset.Code, r.Latitude, r.Longitude, r.Description, r.PhotoUrl,
        r.Status.ToString(), r.WorkOrderId, r.CreatedAt);

    private static ServiceResult<CitizenReportDto> Fail(ServiceError error, string message) => ServiceResult<CitizenReportDto>.Fail(error, message);

    public async Task<ServiceResult<ReportAssetDto>> FindReportAssetAsync(string code, CancellationToken ct)
    {
        var result = await scan.FindByCodeAsync(code, ct);
        return result.Value is { } asset
            ? ServiceResult<ReportAssetDto>.Success(new(asset.Code, asset.AssetTypeName, asset.Street))
            : ServiceResult<ReportAssetDto>.Fail(result.Error!.Value, result.Message!);
    }

    public async Task<ServiceResult<CitizenReportReceipt>> SubmitAsync(SubmitCitizenReportRequest request, string? submitterIp, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            return ServiceResult<CitizenReportReceipt>.Fail(ServiceError.Validation, "Describe the damage.");
        var report = new CitizenReport { Description = request.Description.Trim(), SubmitterIp = submitterIp };
        if (!string.IsNullOrWhiteSpace(request.AssetCode))
        {
            var result = await scan.FindByCodeAsync(request.AssetCode, ct);
            if (result.Value is not { } asset)
                return ServiceResult<CitizenReportReceipt>.Fail(result.Error!.Value, result.Message!);
            report.AssetId = asset.Id;
            report.Latitude = asset.Latitude;
            report.Longitude = asset.Longitude;
        }
        else if (request.Latitude is double latitude && request.Longitude is double longitude
            && double.IsFinite(latitude) && double.IsFinite(longitude))
        {
            report.Latitude = latitude;
            report.Longitude = longitude;
        }
        else
        {
            return ServiceResult<CitizenReportReceipt>.Fail(ServiceError.Validation, "Choose the damaged asset's location on the map.");
        }

        var photo = await photos.SaveCitizenReportAsync(request.Photo, ct);
        if (photo.Value is not { } url)
            return ServiceResult<CitizenReportReceipt>.Fail(photo.Error!.Value, photo.Message!);
        report.PhotoUrl = url;
        db.CitizenReports.Add(report);
        try { await db.SaveChangesAsync(ct); }
        catch
        {
            photos.DiscardCitizenReportPhoto(url);
            throw;
        }
        return ServiceResult<CitizenReportReceipt>.Success(new(report.Id));
    }

    public async Task<PagedResult<CitizenReportDto>> ListAsync(CitizenReportQuery query, CancellationToken ct)
    {
        var q = db.CitizenReports.AsNoTracking().Where(r => query.Status == null || r.Status == query.Status);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Select(ToDto).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }

    public async Task<ServiceResult<CitizenReportDto>> ConvertAsync(int id, ConvertCitizenReportRequest request, int adminId, CancellationToken ct)
    {
        var result = await MaintenanceTransactions.WriteAsync(db, async () =>
        {
            var report = await db.CitizenReports.FirstOrDefaultAsync(r => r.Id == id, ct);
            if (report is null) return Fail(ServiceError.NotFound, "Report not found.");
            if (report.Status != CitizenReportStatus.New) return Fail(ServiceError.Validation, "Only a new report can become a work order.");
            var assetId = report.AssetId ?? request.AssetId;
            if (assetId is null) return Fail(ServiceError.Validation, "Choose the damaged asset.");
            var asset = await db.Assets.FirstOrDefaultAsync(a => a.Id == assetId, ct);
            if (asset is null) return Fail(ServiceError.Validation, "The chosen asset does not exist.");
            // Same rules as a work order made from an inspection.
            if (await db.WorkOrders.AnyAsync(w => w.AssetId == asset.Id && w.Status != WorkOrderStatus.Verified && w.Status != WorkOrderStatus.Cancelled, ct))
                return Fail(ServiceError.Conflict, "This asset already has an open work order.");
            if (asset.Status != AssetStatus.Active) return Fail(ServiceError.Validation, "Only an active asset can enter maintenance.");
            if (string.IsNullOrWhiteSpace(request.Title)) return Fail(ServiceError.Validation, "A title is required.");
            var now = DateTime.UtcNow;
            if (request.DueDate!.Value.UtcDateTime <= now) return Fail(ServiceError.Validation, "Due date must be in the future.");

            var order = new WorkOrder
            {
                AssetId = asset.Id, CreatedById = adminId, Title = request.Title.Trim(), Description = report.Description,
                Priority = request.Priority!.Value, Status = WorkOrderStatus.Open, CreatedAt = now, DueDate = request.DueDate.Value.UtcDateTime,
            };
            asset.Status = AssetStatus.UnderMaintenance;
            report.AssetId = asset.Id;
            report.Status = CitizenReportStatus.Converted;
            report.WorkOrder = order;
            await db.SaveChangesAsync(ct);

            if (order.Priority == WorkOrderPriority.Urgent)
            {
                var admins = await db.Users.Where(u => u.IsActive && u.Role.Name == RoleNames.Admin).Select(u => u.Id).ToListAsync(ct);
                foreach (var admin in admins) events.Add(admin, order.Id, "Urgent work order", $"Urgent work order #{order.Id} was created.");
                await db.SaveChangesAsync(ct);
            }
            return await LoadAsync(id, ct);
        }, ct);
        await events.FinishAsync(result.IsSuccess);
        return result;
    }

    public async Task<ServiceResult<CitizenReportDto>> DismissAsync(int id, CancellationToken ct)
    {
        // One conditional UPDATE, so a report converted at the same moment cannot be dismissed as well.
        var changed = await db.CitizenReports.Where(r => r.Id == id && r.Status == CitizenReportStatus.New)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, CitizenReportStatus.Dismissed), ct);
        if (changed == 1) return await LoadAsync(id, ct);
        return await db.CitizenReports.AnyAsync(r => r.Id == id, ct)
            ? Fail(ServiceError.Validation, "Only a new report can be dismissed.")
            : Fail(ServiceError.NotFound, "Report not found.");
    }

    private async Task<ServiceResult<CitizenReportDto>> LoadAsync(int id, CancellationToken ct) =>
        ServiceResult<CitizenReportDto>.Success(await db.CitizenReports.AsNoTracking().Where(r => r.Id == id).Select(ToDto).SingleAsync(ct));
}
