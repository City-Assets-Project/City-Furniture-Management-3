using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.WorkOrders;
using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IWorkOrderService
{
    Task<ServiceResult<PagedResult<WorkOrderDto>>> ListAsync(WorkOrderQuery query, int userId, string role, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> GetAsync(int id, int userId, string role, CancellationToken ct);
    Task<List<WorkOrderMapPoint>> MyMapAsync(int userId, CancellationToken ct);
    Task<ServiceResult<List<EligibleTechnicianDto>>> EligibleTechniciansAsync(int id, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> CreateAsync(CreateWorkOrderRequest request, int userId, string role, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> AssignAsync(int id, int technicianId, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> StartAsync(int id, int technicianId, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> CompleteAsync(int id, int technicianId, CompleteWorkOrderRequest request, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> VerifyAsync(int id, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> ReopenAsync(int id, ReopenWorkOrderRequest request, CancellationToken ct);
    Task<ServiceResult<WorkOrderDto>> CancelAsync(int id, CancellationToken ct);
}

/// <summary>FR-17–21. The only write methods are explicit lifecycle transitions; there is no generic status setter.</summary>
public sealed class WorkOrderService(AppDbContext db, MaintenancePhotoStore photos, MaintenanceNotificationEvents events) : IWorkOrderService
{
    private IQueryable<WorkOrder> Details() => db.WorkOrders.Include(w => w.Asset).ThenInclude(a => a.AssetType)
        .Include(w => w.Asset).ThenInclude(a => a.District).Include(w => w.CreatedBy)
        .Include(w => w.AssignedTo).Include(w => w.Inspection);
    private static bool IsOverdue(WorkOrder w, DateTime now) => w.DueDate < now &&
        (w.Status is WorkOrderStatus.Open or WorkOrderStatus.Assigned or WorkOrderStatus.InProgress);
    private static WorkOrderDto ToDto(WorkOrder w) => new(w.Id, w.AssetId, w.Asset.Code, w.Asset.AssetTypeId,
        w.Asset.AssetType.Name, w.Asset.District.Name, w.Asset.Street, w.Asset.Status.ToString(), w.InspectionId,
        w.CreatedById, w.CreatedBy.FullName, w.AssignedToId, w.AssignedTo?.FullName, w.Title, w.Description,
        w.Priority.ToString(), w.Status.ToString(), w.DueDate, w.CreatedAt, w.AssignedAt, w.StartedAt,
        w.CompletedAt, w.VerifiedAt, w.Inspection?.PhotoUrl, w.AfterPhotoUrl, w.ActualCost, w.ReopenReason,
        IsOverdue(w, DateTime.UtcNow), w.Asset.Latitude, w.Asset.Longitude);

    private IQueryable<WorkOrder> Visible(int userId, string role) => role == RoleNames.Technician
        ? Details().Where(w => w.AssignedToId == userId) : Details();
    private static ServiceResult<WorkOrderDto> Invalid(string message) => ServiceResult<WorkOrderDto>.Fail(ServiceError.Validation, message);
    private static ServiceResult<WorkOrderDto> Missing() => ServiceResult<WorkOrderDto>.Fail(ServiceError.NotFound, "Work order not found.");
    private static ServiceResult<WorkOrderDto> Conflict(string message) => ServiceResult<WorkOrderDto>.Fail(ServiceError.Conflict, message);
    // For technician ownership checks, return NotFound rather than expose another technician's order.
    private async Task<WorkOrder?> FindAsync(int id, int? technicianId, CancellationToken ct) =>
        await Details().FirstOrDefaultAsync(w => w.Id == id && (technicianId == null || w.AssignedToId == technicianId), ct);

    private async Task<ServiceResult<WorkOrderDto>> WriteAsync(Func<Task<ServiceResult<WorkOrderDto>>> action, CancellationToken ct)
    {
        var result = await MaintenanceTransactions.WriteAsync(db, action, ct);
        await events.FinishAsync(result.IsSuccess);
        return result;
    }
    private async Task<ServiceResult<WorkOrderDto>> SaveAsync(WorkOrder w, CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        // Requery all DTO navigations, including the newly assigned technician.
        var saved = await Details().AsNoTracking().SingleAsync(x => x.Id == w.Id, ct);
        return ServiceResult<WorkOrderDto>.Success(ToDto(saved));
    }
    private static bool ParseNamed<T>(string? text, out T value) where T : struct, Enum =>
        Enum.TryParse(text, true, out value) && Enum.IsDefined(value) &&
        string.Equals(text?.Trim(), value.ToString(), StringComparison.OrdinalIgnoreCase);

    public async Task<ServiceResult<PagedResult<WorkOrderDto>>> ListAsync(WorkOrderQuery request, int userId, string role, CancellationToken ct)
    {
        var q = Visible(userId, role).AsNoTracking();
        if (request.AssetId.HasValue) q = q.Where(w => w.AssetId == request.AssetId);
        if (request.DistrictId.HasValue) q = q.Where(w => w.Asset.DistrictId == request.DistrictId);
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            string pattern = $"%{request.Search.Trim()}%";
            q = q.Where(w => EF.Functions.ILike(w.Title, pattern) || EF.Functions.ILike(w.Asset.Code, pattern));
        }
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!ParseNamed<WorkOrderStatus>(request.Status, out var status))
                return ServiceResult<PagedResult<WorkOrderDto>>.Fail(ServiceError.Validation, "Invalid status filter.");
            q = q.Where(w => w.Status == status);
        }
        if (!string.IsNullOrWhiteSpace(request.Priority))
        {
            if (!ParseNamed<WorkOrderPriority>(request.Priority, out var priority))
                return ServiceResult<PagedResult<WorkOrderDto>>.Fail(ServiceError.Validation, "Invalid priority filter.");
            q = q.Where(w => w.Priority == priority);
        }
        if (request.OpenOnly) q = q.Where(w => w.Status != WorkOrderStatus.Verified && w.Status != WorkOrderStatus.Cancelled);
        var now = DateTime.UtcNow;
        if (request.CompletedThisMonth)
        {
            var start = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = start.AddMonths(1);
            q = q.Where(w => w.CompletedAt >= start && w.CompletedAt < end &&
                (w.Status == WorkOrderStatus.Completed || w.Status == WorkOrderStatus.Verified));
        }
        if (request.Overdue == true) q = q.Where(w => w.DueDate < now &&
            (w.Status == WorkOrderStatus.Open || w.Status == WorkOrderStatus.Assigned || w.Status == WorkOrderStatus.InProgress));
        if (request.Overdue == false) q = q.Where(w => w.DueDate >= now ||
            (w.Status != WorkOrderStatus.Open && w.Status != WorkOrderStatus.Assigned && w.Status != WorkOrderStatus.InProgress));
        var count = await q.CountAsync(ct);
        var items = await q.OrderByDescending(w => w.CreatedAt).ThenByDescending(w => w.Id)
            .Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToListAsync(ct);
        return ServiceResult<PagedResult<WorkOrderDto>>.Success(new(items.Select(ToDto).ToList(), count, request.Page, request.PageSize));
    }

    public async Task<ServiceResult<WorkOrderDto>> GetAsync(int id, int userId, string role, CancellationToken ct)
    {
        var w = await Visible(userId, role).AsNoTracking().FirstOrDefaultAsync(w => w.Id == id, ct);
        return w is null ? Missing() : ServiceResult<WorkOrderDto>.Success(ToDto(w));
    }

    public async Task<List<WorkOrderMapPoint>> MyMapAsync(int userId, CancellationToken ct)
    {
        var items = await db.WorkOrders.AsNoTracking().Include(w => w.Asset)
            .Where(w => w.AssignedToId == userId && w.Status != WorkOrderStatus.Verified && w.Status != WorkOrderStatus.Cancelled)
            .OrderBy(w => w.DueDate).ThenBy(w => w.Id).ToListAsync(ct);
        var now = DateTime.UtcNow;
        return items.Select(w => new WorkOrderMapPoint(w.Id, w.Asset.Code, w.Title, w.Priority.ToString(), w.Status.ToString(),
            IsOverdue(w, now), w.Asset.Latitude, w.Asset.Longitude)).ToList();
    }
    private IQueryable<User> Eligible(int typeId) => db.Users.Where(u => u.IsActive && u.Role.Name == RoleNames.Technician &&
        u.Specialties.Any(s => s.AssetTypeId == typeId));
    public async Task<ServiceResult<List<EligibleTechnicianDto>>> EligibleTechniciansAsync(int id, CancellationToken ct)
    {
        var w = await db.WorkOrders.AsNoTracking().Include(w => w.Asset).FirstOrDefaultAsync(w => w.Id == id, ct);
        if (w is null) return ServiceResult<List<EligibleTechnicianDto>>.Fail(ServiceError.NotFound, "Work order not found.");
        return ServiceResult<List<EligibleTechnicianDto>>.Success(await Eligible(w.Asset.AssetTypeId)
            .OrderBy(u => u.FullName).Select(u => new EligibleTechnicianDto(u.Id, u.FullName)).ToListAsync(ct));
    }

    public Task<ServiceResult<WorkOrderDto>> CreateAsync(CreateWorkOrderRequest request, int userId, string role, CancellationToken ct) => WriteAsync(async () =>
    {
        var i = await db.Inspections.Include(x => x.Asset).FirstOrDefaultAsync(x => x.Id == request.InspectionId, ct);
        if (i is null) return ServiceResult<WorkOrderDto>.Fail(ServiceError.NotFound, "Inspection not found.");
        if (role == RoleNames.Inspector && i.InspectorId != userId)
            return ServiceResult<WorkOrderDto>.Fail(ServiceError.NotFound, "Inspection not found in your inspections.");
        if (i.ConditionRating > 2) return Invalid("A work order requires an inspection rated 1 or 2.");
        if (await db.WorkOrders.AnyAsync(w => w.AssetId == i.AssetId && w.Status != WorkOrderStatus.Verified && w.Status != WorkOrderStatus.Cancelled, ct))
            return Conflict("This asset already has an open work order.");
        if (await db.WorkOrders.AnyAsync(w => w.InspectionId == i.Id, ct)) return Conflict("An order already exists for this inspection.");
        if (i.Asset.Status != AssetStatus.Active) return Invalid("Only an active asset can enter maintenance.");
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Description)) return Invalid("Title and description are required.");
        if (!ParseNamed<WorkOrderPriority>(request.Priority, out var priority)) return Invalid("Priority must be Low, Medium, High or Urgent.");
        var now = DateTime.UtcNow;
        if (!request.DueDate.HasValue || request.DueDate.Value.UtcDateTime <= now) return Invalid("Due date must be in the future.");
        var w = new WorkOrder { AssetId = i.AssetId, InspectionId = i.Id, CreatedById = userId,
            Title = request.Title.Trim(), Description = request.Description.Trim(), Priority = priority,
            Status = WorkOrderStatus.Open, CreatedAt = now, DueDate = request.DueDate.Value.UtcDateTime };
        i.Asset.Status = AssetStatus.UnderMaintenance;
        db.WorkOrders.Add(w);
        await db.SaveChangesAsync(ct);
        if (priority == WorkOrderPriority.Urgent)
        {
            var ids = await db.Users.Where(u => u.IsActive && u.Role.Name == RoleNames.Admin).Select(u => u.Id).ToListAsync(ct);
            foreach (var id in ids) events.Add(id, w.Id, "Urgent work order", $"Urgent work order #{w.Id} was created.");
        }
        return await SaveAsync(w, ct);
    }, ct);

    public Task<ServiceResult<WorkOrderDto>> AssignAsync(int id, int technicianId, CancellationToken ct) => WriteAsync(async () =>
    {
        var w = await FindAsync(id, null, ct);
        if (w is null) return Missing();
        if (w.Status != WorkOrderStatus.Open) return Invalid("Only Open orders can be assigned.");
        if (!await Eligible(w.Asset.AssetTypeId).AnyAsync(u => u.Id == technicianId, ct)) return Invalid("Technician is inactive or lacks the required specialty.");
        w.AssignedToId = technicianId; w.AssignedAt = DateTime.UtcNow; w.Status = WorkOrderStatus.Assigned;
        events.Add(technicianId, id, "New work order", $"Work order #{id} has been assigned to you.");
        return await SaveAsync(w, ct);
    }, ct);

    public Task<ServiceResult<WorkOrderDto>> StartAsync(int id, int technicianId, CancellationToken ct) => WriteAsync(async () =>
    {
        var w = await FindAsync(id, technicianId, ct);
        if (w is null) return Missing();
        if (w.Status != WorkOrderStatus.Assigned) return Invalid("Only Assigned orders can be started.");
        w.Status = WorkOrderStatus.InProgress; w.StartedAt = DateTime.UtcNow;
        return await SaveAsync(w, ct);
    }, ct);

    public Task<ServiceResult<WorkOrderDto>> CompleteAsync(int id, int technicianId, CompleteWorkOrderRequest request, CancellationToken ct) => WriteAsync(async () =>
    {
        var w = await FindAsync(id, technicianId, ct);
        if (w is null) return Missing();
        if (w.Status != WorkOrderStatus.InProgress) return Invalid("Only InProgress orders can be completed.");
        if (!photos.Exists(request.AfterPhotoUrl?.Trim())) return Invalid("Upload a valid after photo first.");
        if (!request.ActualCost.HasValue || request.ActualCost.Value < 0 || request.ActualCost.Value > 9999999999999999.99m ||
            decimal.Round(request.ActualCost.Value, 2) != request.ActualCost.Value) return Invalid("Actual cost must be nonnegative with at most two decimal places.");
        w.AfterPhotoUrl = request.AfterPhotoUrl!.Trim(); w.ActualCost = request.ActualCost.Value;
        w.CompletedAt = DateTime.UtcNow; w.Status = WorkOrderStatus.Completed;
        var recipient = w.Inspection?.InspectorId ?? w.CreatedById;
        events.Add(recipient, id, "Repair completed", $"Work order #{id} is ready for verification.");
        return await SaveAsync(w, ct);
    }, ct);

    public Task<ServiceResult<WorkOrderDto>> VerifyAsync(int id, CancellationToken ct) => WriteAsync(async () =>
    {
        var w = await FindAsync(id, null, ct);
        if (w is null) return Missing();
        if (w.Status != WorkOrderStatus.Completed) return Invalid("Only Completed orders can be verified.");
        if (w.Asset.Status != AssetStatus.UnderMaintenance) return Conflict("Asset is not under maintenance.");
        w.Status = WorkOrderStatus.Verified; w.VerifiedAt = DateTime.UtcNow;
        w.Asset.Status = AssetStatus.Active; w.Asset.ConditionRating = 5;
        if (w.AssignedToId.HasValue) events.Add(w.AssignedToId.Value, id, "Repair verified", $"Work order #{id} was verified.");
        return await SaveAsync(w, ct);
    }, ct);

    public Task<ServiceResult<WorkOrderDto>> ReopenAsync(int id, ReopenWorkOrderRequest request, CancellationToken ct) => WriteAsync(async () =>
    {
        var w = await FindAsync(id, null, ct);
        if (w is null) return Missing();
        if (w.Status != WorkOrderStatus.Completed) return Invalid("Only Completed orders can be reopened.");
        if (w.Asset.Status != AssetStatus.UnderMaintenance) return Conflict("Asset is not under maintenance.");
        if (string.IsNullOrWhiteSpace(request.Reason)) return Invalid("A reopen reason is required.");
        if (!w.AssignedToId.HasValue || !await Eligible(w.Asset.AssetTypeId).AnyAsync(u => u.Id == w.AssignedToId, ct))
            return Conflict("The assigned technician is no longer eligible. Ask an admin to restore eligibility before reopening.");
        var reason = request.Reason.Trim();
        w.Status = WorkOrderStatus.Assigned; w.ReopenReason = reason;
        w.StartedAt = null; w.CompletedAt = null; w.VerifiedAt = null; w.AfterPhotoUrl = null; w.ActualCost = null;
        events.Add(w.AssignedToId.Value, id, "Work order reopened", reason);
        return await SaveAsync(w, ct);
    }, ct);

    public Task<ServiceResult<WorkOrderDto>> CancelAsync(int id, CancellationToken ct) => WriteAsync(async () =>
    {
        var w = await FindAsync(id, null, ct);
        if (w is null) return Missing();
        if (w.Status != WorkOrderStatus.Open && w.Status != WorkOrderStatus.Assigned) return Invalid("Only Open or Assigned orders can be cancelled.");
        if (w.Asset.Status != AssetStatus.UnderMaintenance) return Conflict("Asset is not under maintenance.");
        w.Status = WorkOrderStatus.Cancelled; w.Asset.Status = AssetStatus.Active;
        return await SaveAsync(w, ct);
    }, ct);
}
