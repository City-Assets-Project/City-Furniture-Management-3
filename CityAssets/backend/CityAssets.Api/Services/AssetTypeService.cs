using CityAssets.Api.DTOs.AssetTypes;
using CityAssets.Core.Entities;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IAssetTypeService
{
    Task<List<AssetTypeDto>> GetAllAsync(CancellationToken ct = default);
    Task<AssetTypeDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<AssetTypeDto>> CreateAsync(AssetTypeRequest request, CancellationToken ct = default);
    Task<ServiceResult<AssetTypeDto>> UpdateAsync(int id, AssetTypeRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>FR-07: asset types (Bench, Streetlight...).</summary>
public class AssetTypeService : IAssetTypeService
{
    private readonly AppDbContext _db;

    public AssetTypeService(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<AssetTypeDto>> GetAllAsync(CancellationToken ct = default) =>
        _db.AssetTypes
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new AssetTypeDto(t.Id, t.Name, t.Prefix, t.IconName, t.Assets.Count))
            .ToListAsync(ct);

    public Task<AssetTypeDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.AssetTypes
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new AssetTypeDto(t.Id, t.Name, t.Prefix, t.IconName, t.Assets.Count))
            .FirstOrDefaultAsync(ct);

    public async Task<ServiceResult<AssetTypeDto>> CreateAsync(AssetTypeRequest request, CancellationToken ct = default)
    {
        var (name, prefix, icon) = Normalize(request);

        var duplicate = await FindDuplicateAsync(name, prefix, exceptId: null, ct);
        if (duplicate is not null)
        {
            return ServiceResult<AssetTypeDto>.Fail(ServiceError.Conflict, duplicate);
        }

        var type = new AssetType { Name = name, Prefix = prefix, IconName = icon };
        _db.AssetTypes.Add(type);
        return await SaveAsync(type, assetCount: 0, ct);
    }

    public async Task<ServiceResult<AssetTypeDto>> UpdateAsync(int id, AssetTypeRequest request, CancellationToken ct = default)
    {
        var type = await _db.AssetTypes.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (type is null)
        {
            return ServiceResult<AssetTypeDto>.Fail(ServiceError.NotFound, $"Asset type {id} does not exist.");
        }

        var (name, prefix, icon) = Normalize(request);
        var assetCount = await _db.Assets.CountAsync(a => a.AssetTypeId == id, ct);

        // Existing codes such as BEN-000123 are built from the prefix, so it is fixed once assets use it.
        if (prefix != type.Prefix && assetCount > 0)
        {
            return ServiceResult<AssetTypeDto>.Fail(ServiceError.Conflict,
                $"The prefix cannot change: {assetCount} assets already have codes starting with {type.Prefix}.");
        }

        var duplicate = await FindDuplicateAsync(name, prefix, exceptId: id, ct);
        if (duplicate is not null)
        {
            return ServiceResult<AssetTypeDto>.Fail(ServiceError.Conflict, duplicate);
        }

        type.Name = name;
        type.Prefix = prefix;
        type.IconName = icon;
        return await SaveAsync(type, assetCount, ct);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken ct = default)
    {
        var type = await _db.AssetTypes.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (type is null)
        {
            return ServiceResult<bool>.Fail(ServiceError.NotFound, $"Asset type {id} does not exist.");
        }

        // Assets keep their history (even Removed ones), so their type must stay.
        var assetCount = await _db.Assets.CountAsync(a => a.AssetTypeId == id, ct);
        if (assetCount > 0)
        {
            return ServiceResult<bool>.Fail(ServiceError.Conflict,
                $"This asset type is used by {assetCount} assets and cannot be deleted.");
        }

        // Technician specialties for this type are deleted with it (cascade).
        _db.AssetTypes.Remove(type);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<bool>.Success(true);
    }

    private static (string Name, string Prefix, string Icon) Normalize(AssetTypeRequest request) =>
        (request.Name.Trim(), request.Prefix.Trim().ToUpperInvariant(), request.IconName.Trim());

    /// <summary>Returns a message when another type already has this name or prefix (names are compared without case).</summary>
    private async Task<string?> FindDuplicateAsync(string name, string prefix, int? exceptId, CancellationToken ct)
    {
        var others = _db.AssetTypes.Where(t => exceptId == null || t.Id != exceptId);

        if (await others.AnyAsync(t => t.Name.ToLower() == name.ToLower(), ct))
        {
            return $"An asset type named {name} already exists.";
        }

        if (await others.AnyAsync(t => t.Prefix == prefix, ct))
        {
            return $"The prefix {prefix} is already used by another asset type.";
        }

        return null;
    }

    private async Task<ServiceResult<AssetTypeDto>> SaveAsync(AssetType type, int assetCount, CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return ServiceResult<AssetTypeDto>.Fail(ServiceError.Conflict, "An asset type with this name or prefix already exists.");
        }

        return ServiceResult<AssetTypeDto>.Success(
            new AssetTypeDto(type.Id, type.Name, type.Prefix, type.IconName, assetCount));
    }
}
