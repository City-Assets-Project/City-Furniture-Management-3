using CityAssets.Api.DTOs.Operations;
using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IDashboardService
{
    Task<DashboardDto> GetAsync(int userId, string role, CancellationToken ct);
}

/// <summary>FR-25: the home page numbers, limited to what each role is responsible for.</summary>
public sealed class DashboardService(AppDbContext db) : IDashboardService
{
    public async Task<DashboardDto> GetAsync(int userId, string role, CancellationToken ct)
    {
        var assets = db.Assets.AsNoTracking().Where(a => a.Status != AssetStatus.Removed);
        var orders = db.WorkOrders.AsNoTracking()
            .Where(w => w.Status != WorkOrderStatus.Verified && w.Status != WorkOrderStatus.Cancelled);
        var scope = "All districts";

        if (role == RoleNames.Inspector)
        {
            // Read from the database, not from the token: the admin may have moved the inspector since login.
            var district = await db.Users.Where(u => u.Id == userId)
                .Select(u => new { u.DistrictId, Name = u.District!.Name }).SingleAsync(ct);
            assets = assets.Where(a => a.DistrictId == district.DistrictId);
            orders = orders.Where(w => w.Asset.DistrictId == district.DistrictId);
            scope = district.Name;
        }
        else if (role == RoleNames.Technician)
        {
            orders = orders.Where(w => w.AssignedToId == userId);
            scope = "My work";
        }

        var now = DateTime.UtcNow;
        var byStatus = await orders.GroupBy(w => w.Status).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, ct);
        var overdue = await orders.CountAsync(w => w.DueDate < now && w.Status != WorkOrderStatus.Completed, ct);
        // Completed orders have no work left, so they are counted separately and not listed as due.
        var due = await orders.Where(w => w.Status != WorkOrderStatus.Completed)
            .OrderBy(w => w.DueDate).ThenBy(w => w.Id).Take(6)
            .Select(w => new { w.Id, w.Title, w.Asset.Code, w.Priority, w.Status, w.DueDate }).ToListAsync(ct);

        int? total = null, underMaintenance = null, newReports = null;
        ConditionCountsDto? conditions = null;
        if (role != RoleNames.Technician)
        {
            var rows = await assets.GroupBy(a => new { a.Status, a.ConditionRating })
                .Select(g => new { g.Key.Status, Rating = g.Key.ConditionRating, Count = g.Count() }).ToListAsync(ct);
            int Sum(Func<int?, bool> match) => rows.Where(r => match(r.Rating)).Sum(r => r.Count);
            total = Sum(_ => true);
            underMaintenance = rows.Where(r => r.Status == AssetStatus.UnderMaintenance).Sum(r => r.Count);
            conditions = new(Sum(r => r >= 4), Sum(r => r == 3), Sum(r => r <= 2), Sum(r => r is null));
        }
        if (role == RoleNames.Admin)
        {
            newReports = await db.CitizenReports.CountAsync(r => r.Status == CitizenReportStatus.New, ct);
        }

        int Count(WorkOrderStatus status) => byStatus.GetValueOrDefault(status);
        return new(scope, total, underMaintenance, conditions, byStatus.Values.Sum(), overdue,
            Count(WorkOrderStatus.Assigned), Count(WorkOrderStatus.InProgress), Count(WorkOrderStatus.Completed), newReports,
            due.Select(w => new DashboardOrderDto(w.Id, w.Title, w.Code, w.Priority.ToString(), w.Status.ToString(), w.DueDate, w.DueDate < now)).ToList());
    }
}
