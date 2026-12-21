using CityAssets.Api.DTOs.Assets;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IAssetScanService
{
    Task<ServiceResult<AssetDto>> FindByCodeAsync(string code, CancellationToken ct = default);
}

/// <summary>QR tags (brief 6.2): finds an asset from the code inside the scanned link, with a clear message when it cannot be opened.</summary>
public class AssetScanService : IAssetScanService
{
    private readonly AppDbContext _db;

    public AssetScanService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<AssetDto>> FindByCodeAsync(string code, CancellationToken ct = default)
    {
        var clean = code.Trim().ToUpperInvariant();

        var asset = await _db.Assets
            .AsNoTracking()
            .Include(a => a.AssetType)
            .Include(a => a.District)
            .FirstOrDefaultAsync(a => a.Code == clean, ct);

        if (asset is null)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.NotFound, $"No asset has the code {clean}.");
        }

        // A removed asset keeps its history but is no longer in the field.
        if (asset.Status == AssetStatus.Removed)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.NotFound, $"The asset {clean} was removed.");
        }

        return ServiceResult<AssetDto>.Success(ToDto(asset));
    }

    private static AssetDto ToDto(Asset a) => new(
        a.Id, a.Code, a.AssetTypeId, a.AssetType.Name, a.AssetType.IconName,
        a.DistrictId, a.District.Name, a.Street, a.Latitude, a.Longitude,
        a.InstallDate, a.PhotoUrl, a.ConditionRating, a.Status.ToString(), a.LastInspectedAt);
}