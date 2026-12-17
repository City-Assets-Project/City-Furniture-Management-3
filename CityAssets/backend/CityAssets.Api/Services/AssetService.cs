using CityAssets.Api.DTOs.Assets;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IAssetService
{
    Task<AssetDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<AssetDto>> CreateAsync(AssetRequest request, CancellationToken ct = default);
}

/// <summary>FR-10: create an asset. The code (for example BEN-000123) is built from the asset type prefix.</summary>
public class AssetService : IAssetService
{
    private readonly AppDbContext _db;

    public AssetService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<AssetDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var asset = await _db.Assets
            .AsNoTracking()
            .Include(a => a.AssetType)
            .Include(a => a.District)
            .FirstOrDefaultAsync(a => a.Id == id, ct);

        return asset is null ? null : ToDto(asset);
    }

    public async Task<ServiceResult<AssetDto>> CreateAsync(AssetRequest request, CancellationToken ct = default)
    {
        var type = await _db.AssetTypes.AsNoTracking().FirstOrDefaultAsync(t => t.Id == request.AssetTypeId, ct);
        if (type is null)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.Validation, $"Asset type {request.AssetTypeId} does not exist.");
        }

        var district = await _db.Districts.AsNoTracking().FirstOrDefaultAsync(d => d.Id == request.DistrictId, ct);
        if (district is null)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.Validation, $"District {request.DistrictId} does not exist.");
        }

        var asset = new Asset
        {
            Code = await NextCodeAsync(type.Prefix, ct),
            AssetTypeId = type.Id,
            DistrictId = district.Id,
            Street = request.Street.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            InstallDate = ToUtc(request.InstallDate),
            PhotoUrl = request.PhotoUrl,
            Status = AssetStatus.Active, // brief 5.2: a new asset starts Active
        };

        _db.Assets.Add(asset);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // Two admins created an asset of the same type at the same moment.
            return ServiceResult<AssetDto>.Fail(ServiceError.Conflict, "Another asset took this code. Please try again.");
        }

        asset.AssetType = type;
        asset.District = district;
        return ServiceResult<AssetDto>.Success(ToDto(asset));
    }

    /// <summary>Next free code for this prefix: BEN-000001, BEN-000002, ...</summary>
    private async Task<string> NextCodeAsync(string prefix, CancellationToken ct)
    {
        var last = await _db.Assets
            .Where(a => a.Code.StartsWith(prefix + "-"))
            .OrderByDescending(a => a.Code)
            .Select(a => a.Code)
            .FirstOrDefaultAsync(ct);

        var next = 1;
        if (last is not null && int.TryParse(last[(prefix.Length + 1)..], out var number))
        {
            next = number + 1;
        }

        return $"{prefix}-{next:D6}";
    }

    // The database stores all dates in UTC.
    private static DateTime ToUtc(DateTime date) =>
        date.Kind == DateTimeKind.Utc ? date : DateTime.SpecifyKind(date, DateTimeKind.Utc);

    private static AssetDto ToDto(Asset a) => new(
        a.Id, a.Code, a.AssetTypeId, a.AssetType.Name, a.AssetType.IconName,
        a.DistrictId, a.District.Name, a.Street, a.Latitude, a.Longitude,
        a.InstallDate, a.PhotoUrl, a.ConditionRating, a.Status.ToString(), a.LastInspectedAt);
}