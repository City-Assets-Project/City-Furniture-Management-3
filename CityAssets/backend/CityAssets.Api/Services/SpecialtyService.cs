using CityAssets.Api.DTOs.Users;
using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface ISpecialtyService
{
    Task<ServiceResult<List<SpecialtyDto>>> GetAsync(int technicianId, CancellationToken ct = default);
    Task<ServiceResult<List<SpecialtyDto>>> SetAsync(int technicianId, SetSpecialtiesRequest request, CancellationToken ct = default);
}

/// <summary>
/// FR-09: technician specialties = the asset types a technician can repair (TechnicianSpecialty table).
/// FR-18 uses them: a work order can only be assigned to a technician with the asset's type.
/// </summary>
public class SpecialtyService : ISpecialtyService
{
    private readonly AppDbContext _db;

    public SpecialtyService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<List<SpecialtyDto>>> GetAsync(int technicianId, CancellationToken ct = default)
    {
        var check = await CheckTechnicianAsync(technicianId, ct);
        if (check is not null)
        {
            return check;
        }

        return ServiceResult<List<SpecialtyDto>>.Success(await LoadAsync(technicianId, ct));
    }

    public async Task<ServiceResult<List<SpecialtyDto>>> SetAsync(int technicianId, SetSpecialtiesRequest request, CancellationToken ct = default)
    {
        var check = await CheckTechnicianAsync(technicianId, ct);
        if (check is not null)
        {
            return check;
        }

        var wanted = request.AssetTypeIds!.Distinct().ToList();

        var existingTypeIds = await _db.AssetTypes.Where(t => wanted.Contains(t.Id)).Select(t => t.Id).ToListAsync(ct);
        var unknown = wanted.Except(existingTypeIds).ToList();
        if (unknown.Count > 0)
        {
            return ServiceResult<List<SpecialtyDto>>.Fail(ServiceError.Validation,
                $"Unknown asset type ids: {string.Join(", ", unknown)}.");
        }

        var current = await _db.TechnicianSpecialties.Where(s => s.TechnicianId == technicianId).ToListAsync(ct);
        var toRemove = current.Where(s => !wanted.Contains(s.AssetTypeId)).ToList();
        var toAdd = wanted.Except(current.Select(s => s.AssetTypeId)).ToList();

        // A technician working on a bench must keep the Bench specialty until that work is done.
        var removedTypeIds = toRemove.Select(s => s.AssetTypeId).ToList();
        if (removedTypeIds.Count > 0)
        {
            var busyTypes = await _db.WorkOrders
                .Where(w => w.AssignedToId == technicianId
                            && (w.Status == WorkOrderStatus.Assigned || w.Status == WorkOrderStatus.InProgress)
                            && removedTypeIds.Contains(w.Asset.AssetTypeId))
                .Select(w => w.Asset.AssetType.Name)
                .Distinct()
                .ToListAsync(ct);

            if (busyTypes.Count > 0)
            {
                return ServiceResult<List<SpecialtyDto>>.Fail(ServiceError.Conflict,
                    $"Cannot remove {string.Join(", ", busyTypes)}: the technician has assigned or in-progress work orders on these asset types.");
            }
        }

        _db.TechnicianSpecialties.RemoveRange(toRemove);
        _db.TechnicianSpecialties.AddRange(toAdd.Select(id => new TechnicianSpecialty { TechnicianId = technicianId, AssetTypeId = id }));
        await _db.SaveChangesAsync(ct);

        return ServiceResult<List<SpecialtyDto>>.Success(await LoadAsync(technicianId, ct));
    }

    /// <summary>Null when the user exists and is a technician; otherwise the error to return.</summary>
    private async Task<ServiceResult<List<SpecialtyDto>>?> CheckTechnicianAsync(int userId, CancellationToken ct)
    {
        var role = await _db.Users.Where(u => u.Id == userId).Select(u => u.Role.Name).FirstOrDefaultAsync(ct);
        if (role is null)
        {
            return ServiceResult<List<SpecialtyDto>>.Fail(ServiceError.NotFound, $"User {userId} does not exist.");
        }

        if (role != RoleNames.Technician)
        {
            return ServiceResult<List<SpecialtyDto>>.Fail(ServiceError.Validation,
                $"Only technicians have specialties. This user is an {role}.");
        }

        return null;
    }

    private Task<List<SpecialtyDto>> LoadAsync(int technicianId, CancellationToken ct) =>
        _db.TechnicianSpecialties
            .AsNoTracking()
            .Where(s => s.TechnicianId == technicianId)
            .OrderBy(s => s.AssetType.Name)
            .Select(s => new SpecialtyDto(s.AssetTypeId, s.AssetType.Name, s.AssetType.Prefix, s.AssetType.IconName))
            .ToListAsync(ct);
}
