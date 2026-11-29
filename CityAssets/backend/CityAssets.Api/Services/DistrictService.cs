using CityAssets.Api.DTOs.Districts;
using CityAssets.Core.Entities;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IDistrictService
{
    Task<List<DistrictDto>> GetAllAsync(CancellationToken ct = default);
    Task<DistrictDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<DistrictDto>> CreateAsync(DistrictRequest request, CancellationToken ct = default);
    Task<ServiceResult<DistrictDto>> UpdateAsync(int id, DistrictRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken ct = default);
}

/// <summary>FR-08: districts of the city.</summary>
public class DistrictService : IDistrictService
{
    private readonly AppDbContext _db;

    public DistrictService(AppDbContext db)
    {
        _db = db;
    }

    public Task<List<DistrictDto>> GetAllAsync(CancellationToken ct = default) =>
        _db.Districts
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DistrictDto(d.Id, d.Name, d.Assets.Count, d.Users.Count))
            .ToListAsync(ct);

    public Task<DistrictDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        _db.Districts
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DistrictDto(d.Id, d.Name, d.Assets.Count, d.Users.Count))
            .FirstOrDefaultAsync(ct);

    public async Task<ServiceResult<DistrictDto>> CreateAsync(DistrictRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        if (await NameExistsAsync(name, exceptId: null, ct))
        {
            return Duplicate(name);
        }

        var district = new District { Name = name };
        _db.Districts.Add(district);
        if (!await TrySaveAsync(ct))
        {
            return Duplicate(name);
        }

        return ServiceResult<DistrictDto>.Success(new DistrictDto(district.Id, district.Name, 0, 0));
    }

    public async Task<ServiceResult<DistrictDto>> UpdateAsync(int id, DistrictRequest request, CancellationToken ct = default)
    {
        var district = await _db.Districts.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (district is null)
        {
            return ServiceResult<DistrictDto>.Fail(ServiceError.NotFound, $"District {id} does not exist.");
        }

        var name = request.Name.Trim();
        if (await NameExistsAsync(name, exceptId: id, ct))
        {
            return Duplicate(name);
        }

        district.Name = name;
        if (!await TrySaveAsync(ct))
        {
            return Duplicate(name);
        }

        return ServiceResult<DistrictDto>.Success((await GetByIdAsync(id, ct))!);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken ct = default)
    {
        var district = await _db.Districts.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (district is null)
        {
            return ServiceResult<bool>.Fail(ServiceError.NotFound, $"District {id} does not exist.");
        }

        // Assets keep their history and users keep their district, so a district in use stays.
        var assetCount = await _db.Assets.CountAsync(a => a.DistrictId == id, ct);
        var userCount = await _db.Users.CountAsync(u => u.DistrictId == id, ct);
        if (assetCount > 0 || userCount > 0)
        {
            return ServiceResult<bool>.Fail(ServiceError.Conflict,
                $"This district is used by {assetCount} assets and {userCount} users and cannot be deleted.");
        }

        _db.Districts.Remove(district);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<bool>.Success(true);
    }

    private Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct) =>
        _db.Districts.AnyAsync(d => (exceptId == null || d.Id != exceptId) && d.Name.ToLower() == name.ToLower(), ct);

    private static ServiceResult<DistrictDto> Duplicate(string name) =>
        ServiceResult<DistrictDto>.Fail(ServiceError.Conflict, $"A district named {name} already exists.");

    /// <summary>Saves; false when the unique index refused it (two requests with the same name at once).</summary>
    private async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            return false;
        }
    }
}
