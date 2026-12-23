using CityAssets.Api.DTOs.Inspections;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Core.Constants;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IInspectionService
{
    Task<ServiceResult<InspectionAssetDto>> ScanAsync(string code, CancellationToken ct);
    Task<ServiceResult<InspectionAssetDto>> AssetAsync(int id, CancellationToken ct);
    Task<ServiceResult<InspectionDto>> CreateAsync(CreateInspectionRequest request, int userId, string role, CancellationToken ct);
    Task<ServiceResult<InspectionDto>> GetAsync(int id, int userId, string role, CancellationToken ct);
    Task<ServiceResult<List<InspectionDto>>> HistoryAsync(int assetId, int userId, string role, CancellationToken ct);
    Task<List<InspectionDto>> EligibleAsync(int userId, string role, CancellationToken ct);
}

public sealed class InspectionService(AppDbContext db, MaintenancePhotoStore photos) : IInspectionService
{
    public async Task<ServiceResult<InspectionAssetDto>> ScanAsync(string code, CancellationToken ct)
    {
        code = code.Trim().ToUpperInvariant();
        return AssetResult(await Assets().FirstOrDefaultAsync(a => a.Code == code, ct));
    }
    public async Task<ServiceResult<InspectionAssetDto>> AssetAsync(int id, CancellationToken ct) =>
        AssetResult(await Assets().FirstOrDefaultAsync(a => a.Id == id, ct));
    private IQueryable<Asset> Assets() => db.Assets.AsNoTracking().Include(a => a.AssetType).Include(a => a.District);
    private static ServiceResult<InspectionAssetDto> AssetResult(Asset? a)
    {
        if (a is null) return ServiceResult<InspectionAssetDto>.Fail(ServiceError.NotFound, "Asset not found.");
        if (a.Status == AssetStatus.Removed) return ServiceResult<InspectionAssetDto>.Fail(ServiceError.Validation, "This asset has been retired.");
        return ServiceResult<InspectionAssetDto>.Success(new(a.Id, a.Code, a.AssetTypeId, a.AssetType.Name,
            a.District.Name, a.Street, a.Status.ToString(), a.ConditionRating, a.PhotoUrl, a.Latitude, a.Longitude));
    }

    public Task<ServiceResult<InspectionDto>> CreateAsync(CreateInspectionRequest request, int userId, string role, CancellationToken ct) =>
        MaintenanceTransactions.WriteAsync(db, async () =>
        {
            var a = await db.Assets.FirstOrDefaultAsync(x => x.Id == request.AssetId, ct);
            if (a is null) return ServiceResult<InspectionDto>.Fail(ServiceError.NotFound, "Asset not found.");
            if (a.Status == AssetStatus.Removed) return ServiceResult<InspectionDto>.Fail(ServiceError.Validation, "Retired assets cannot be inspected.");
            if (request.ConditionRating is < 1 or > 5) return ServiceResult<InspectionDto>.Fail(ServiceError.Validation, "Rating must be 1 to 5.");
            var photo = string.IsNullOrWhiteSpace(request.PhotoUrl) ? null : request.PhotoUrl.Trim();
            if ((request.ConditionRating <= 2 || photo is not null) && !photos.Exists(photo))
                return ServiceResult<InspectionDto>.Fail(ServiceError.Validation, "Upload a valid photo first (required for ratings 1 and 2).");
            var inspection = new Inspection { AssetId = a.Id, InspectorId = userId, ConditionRating = request.ConditionRating,
                Notes = request.Notes?.Trim(), PhotoUrl = photo, InspectedAt = DateTime.UtcNow };
            a.ConditionRating = inspection.ConditionRating;
            a.LastInspectedAt = inspection.InspectedAt;
            db.Inspections.Add(inspection);
            await db.SaveChangesAsync(ct);
            var dto = await Project(db.Inspections.AsNoTracking().Where(i => i.Id == inspection.Id), userId, role).SingleAsync(ct);
            return ServiceResult<InspectionDto>.Success(dto);
        }, ct);

    private static IQueryable<InspectionDto> Project(IQueryable<Inspection> source, int userId, string role) => source.Select(i => new InspectionDto(
        i.Id, i.AssetId, i.Asset.Code, i.InspectorId, i.Inspector.FullName, i.ConditionRating, i.Notes, i.PhotoUrl,
        i.InspectedAt, i.WorkOrder == null ? null : (int?)i.WorkOrder.Id,
        (role == RoleNames.Admin || (role == RoleNames.Inspector && i.InspectorId == userId)) &&
        i.ConditionRating <= 2 && i.WorkOrder == null && i.Asset.Status == AssetStatus.Active &&
        !i.Asset.WorkOrders.Any(w => w.Status != WorkOrderStatus.Verified && w.Status != WorkOrderStatus.Cancelled)));

    public async Task<ServiceResult<InspectionDto>> GetAsync(int id, int userId, string role, CancellationToken ct)
    {
        var dto = await Project(db.Inspections.AsNoTracking().Where(i => i.Id == id), userId, role).FirstOrDefaultAsync(ct);
        return dto is null ? ServiceResult<InspectionDto>.Fail(ServiceError.NotFound, "Inspection not found.") : ServiceResult<InspectionDto>.Success(dto);
    }
    public async Task<ServiceResult<List<InspectionDto>>> HistoryAsync(int assetId, int userId, string role, CancellationToken ct)
    {
        if (!await db.Assets.AnyAsync(a => a.Id == assetId, ct)) return ServiceResult<List<InspectionDto>>.Fail(ServiceError.NotFound, "Asset not found.");
        return ServiceResult<List<InspectionDto>>.Success(await Project(db.Inspections.AsNoTracking().Where(i => i.AssetId == assetId)
            .OrderByDescending(i => i.InspectedAt).ThenByDescending(i => i.Id), userId, role).ToListAsync(ct));
    }
    public Task<List<InspectionDto>> EligibleAsync(int userId, string role, CancellationToken ct) =>
        Project(db.Inspections.AsNoTracking().Where(i =>
            (role == RoleNames.Admin || (role == RoleNames.Inspector && i.InspectorId == userId)) &&
            i.ConditionRating <= 2 && i.WorkOrder == null && i.Asset.Status == AssetStatus.Active &&
            !i.Asset.WorkOrders.Any(w => w.Status != WorkOrderStatus.Verified && w.Status != WorkOrderStatus.Cancelled))
            .OrderByDescending(i => i.InspectedAt).ThenByDescending(i => i.Id), userId, role).ToListAsync(ct);
}
