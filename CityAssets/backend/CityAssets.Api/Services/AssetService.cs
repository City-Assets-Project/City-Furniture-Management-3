using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Assets;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IAssetService
{
    Task<PagedResult<AssetDto>> ListAsync(AssetQuery query, CancellationToken ct = default);
    Task<ServiceResult<List<AssetMarkerDto>>> GetMapAsync(AssetMapQuery query, CancellationToken ct = default);
    Task<AssetDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<AssetDto>> CreateAsync(AssetRequest request, CancellationToken ct = default);
    Task<ServiceResult<AssetDto>> UpdateAsync(int id, AssetRequest request, CancellationToken ct = default);
    Task<ServiceResult<AssetDto>> RetireAsync(int id, CancellationToken ct = default);
}

/// <summary>FR-10, FR-11, FR-12 and FR-14: create, list, map, edit and retire assets. The code (for example BEN-000123) is built from the asset type prefix.</summary>
public class AssetService : IAssetService
{
    private const int MaxMarkers = 2000;

    private readonly AppDbContext _db;

    public AssetService(AppDbContext db)
    {
        _db = db;
    }

    // ---------- FR-11: list with pagination, search, filters and sorting ----------

    public async Task<PagedResult<AssetDto>> ListAsync(AssetQuery query, CancellationToken ct = default)
    {
        var assets = _db.Assets
            .AsNoTracking()
            .Include(a => a.AssetType)
            .Include(a => a.District)
            .AsQueryable();

        if (query.Status is AssetStatus status)
        {
            assets = assets.Where(a => a.Status == status);
        }
        else
        {
            // Removed assets keep their history but are not part of the normal list.
            assets = assets.Where(a => a.Status != AssetStatus.Removed);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // ILIKE = case-insensitive LIKE in PostgreSQL. % and _ typed by the user are matched literally.
            var pattern = "%" + EscapeLike(query.Search.Trim()) + "%";
            assets = assets.Where(a => EF.Functions.ILike(a.Code, pattern) || EF.Functions.ILike(a.Street, pattern));
        }

        if (query.AssetTypeId is int typeId)
        {
            assets = assets.Where(a => a.AssetTypeId == typeId);
        }

        if (query.DistrictId is int districtId)
        {
            assets = assets.Where(a => a.DistrictId == districtId);
        }

        assets = query.Condition?.ToLowerInvariant() switch
        {
            "good" => assets.Where(a => a.ConditionRating >= 4),
            "fair" => assets.Where(a => a.ConditionRating == 3),
            "poor" => assets.Where(a => a.ConditionRating <= 2),
            "none" => assets.Where(a => a.ConditionRating == null),
            _ => assets,
        };

        var total = await assets.CountAsync(ct);

        var descending = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedQueryable<Asset> ordered;
        if (string.Equals(query.SortBy, "lastInspected", StringComparison.OrdinalIgnoreCase))
        {
            // Assets that were never inspected always come last, in both directions.
            ordered = assets.OrderBy(a => a.LastInspectedAt == null);
            ordered = descending
                ? ordered.ThenByDescending(a => a.LastInspectedAt)
                : ordered.ThenBy(a => a.LastInspectedAt);
        }
        else
        {
            ordered = descending ? assets.OrderByDescending(a => a.Code) : assets.OrderBy(a => a.Code);
        }

        var page = await ordered
            .ThenBy(a => a.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<AssetDto>(page.Select(ToDto).ToList(), total, query.Page, query.PageSize);
    }

    // ---------- FR-12: markers for the visible area of the map ----------

    public async Task<ServiceResult<List<AssetMarkerDto>>> GetMapAsync(AssetMapQuery query, CancellationToken ct = default)
    {
        var minLat = query.MinLat!.Value;
        var maxLat = query.MaxLat!.Value;
        var minLng = query.MinLng!.Value;
        var maxLng = query.MaxLng!.Value;

        if (minLat > maxLat || minLng > maxLng)
        {
            return ServiceResult<List<AssetMarkerDto>>.Fail(ServiceError.Validation, "Each min value must not be greater than its max value.");
        }

        // Removed assets disappear from the map but keep their history (FR-14).
        var assets = _db.Assets
            .AsNoTracking()
            .Where(a => a.Status != AssetStatus.Removed
                && a.Latitude >= minLat && a.Latitude <= maxLat
                && a.Longitude >= minLng && a.Longitude <= maxLng);

        if (query.AssetTypeId is int typeId)
        {
            assets = assets.Where(a => a.AssetTypeId == typeId);
        }

        if (query.DistrictId is int districtId)
        {
            assets = assets.Where(a => a.DistrictId == districtId);
        }

        assets = query.Condition?.ToLowerInvariant() switch
        {
            "good" => assets.Where(a => a.ConditionRating >= 4),
            "fair" => assets.Where(a => a.ConditionRating == 3),
            "poor" => assets.Where(a => a.ConditionRating <= 2),
            "none" => assets.Where(a => a.ConditionRating == null),
            _ => assets,
        };

        var rows = await assets
            .OrderBy(a => a.Code)
            .Take(MaxMarkers)
            .Select(a => new
            {
                a.Id, a.Code, TypeName = a.AssetType.Name, a.AssetType.IconName, a.Street,
                a.Latitude, a.Longitude, a.ConditionRating, a.Status,
            })
            .ToListAsync(ct);

        var markers = rows.Select(r => new AssetMarkerDto(
            r.Id, r.Code, r.TypeName, r.IconName, r.Street, r.Latitude, r.Longitude,
            r.ConditionRating, ConditionGroup(r.ConditionRating), r.Status.ToString())).ToList();

        return ServiceResult<List<AssetMarkerDto>>.Success(markers);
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

    // ---------- FR-10: create ----------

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

    // ---------- FR-14: edit ----------

    public async Task<ServiceResult<AssetDto>> UpdateAsync(int id, AssetRequest request, CancellationToken ct = default)
    {
        var asset = await _db.Assets
            .Include(a => a.AssetType)
            .Include(a => a.District)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (asset is null)
        {
            return NotFound(id);
        }

        // Removed is final (brief 5.2): the history stays, the asset does not change any more.
        if (asset.Status == AssetStatus.Removed)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.Validation, "A removed asset cannot be edited.");
        }

        // The code (for example BEN-000123) is built from the type prefix, so the type is fixed.
        if (request.AssetTypeId != asset.AssetTypeId)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.Validation,
                "The asset type cannot change, because the asset code is built from its prefix.");
        }

        var district = asset.DistrictId == request.DistrictId
            ? asset.District
            : await _db.Districts.FirstOrDefaultAsync(d => d.Id == request.DistrictId, ct);
        if (district is null)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.Validation, $"District {request.DistrictId} does not exist.");
        }

        asset.District = district;
        asset.Street = request.Street.Trim();
        asset.Latitude = request.Latitude;
        asset.Longitude = request.Longitude;
        asset.InstallDate = ToUtc(request.InstallDate);
        asset.PhotoUrl = request.PhotoUrl;

        await _db.SaveChangesAsync(ct);
        return ServiceResult<AssetDto>.Success(ToDto(asset));
    }

    // ---------- FR-14: retire ----------

    public async Task<ServiceResult<AssetDto>> RetireAsync(int id, CancellationToken ct = default)
    {
        var asset = await _db.Assets
            .Include(a => a.AssetType)
            .Include(a => a.District)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (asset is null)
        {
            return NotFound(id);
        }

        if (asset.Status == AssetStatus.Removed)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.Validation, "This asset is already removed.");
        }

        // Brief 5.2: an asset that is UnderMaintenance cannot be retired until its work order is closed.
        if (asset.Status == AssetStatus.UnderMaintenance)
        {
            return ServiceResult<AssetDto>.Fail(ServiceError.Validation,
                "This asset is under maintenance. Close its work order before retiring it.");
        }

        asset.Status = AssetStatus.Removed;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<AssetDto>.Success(ToDto(asset));
    }

    // ---------- helpers ----------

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

    private static ServiceResult<AssetDto> NotFound(int id) =>
        ServiceResult<AssetDto>.Fail(ServiceError.NotFound, $"Asset {id} does not exist.");

    // Same colour groups as the brief: green 4-5, orange 3, red 1-2, grey never inspected.
    private static string ConditionGroup(int? rating) => rating switch
    {
        null => "none",
        >= 4 => "good",
        3 => "fair",
        _ => "poor",
    };

    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    // The database stores all dates in UTC.
    private static DateTime ToUtc(DateTime date) =>
        date.Kind == DateTimeKind.Utc ? date : DateTime.SpecifyKind(date, DateTimeKind.Utc);

    private static AssetDto ToDto(Asset a) => new(
        a.Id, a.Code, a.AssetTypeId, a.AssetType.Name, a.AssetType.IconName,
        a.DistrictId, a.District.Name, a.Street, a.Latitude, a.Longitude,
        a.InstallDate, a.PhotoUrl, a.ConditionRating, a.Status.ToString(), a.LastInspectedAt);
}