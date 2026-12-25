using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IDashboardService
{
    Task<object> GetSummaryAsync(int userId);
    Task<object> GetMonthlyAsync(int userId);
    Task<object> GetDamagedByDistrictAsync(int userId);
}

public class DashboardService(AppDbContext dbContext)
    : IDashboardService
{
    private async Task<User> GetUserAsync(int id)
    {
        return await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id && u.IsActive)
            ?? throw new UnauthorizedAccessException();
    }

    private IQueryable<Asset> GetAssets(User user)
    {
        var query = dbContext.Assets.AsNoTracking();

        if (user.Role.Name == "Inspector")
        {
            query = query.Where(a =>
                a.DistrictId == user.DistrictId);
        }

        return query;
    }

    private IQueryable<WorkOrder> GetOrders(User user)
    {
        var query = dbContext.WorkOrders.AsNoTracking();

        if (user.Role.Name == "Inspector")
        {
            query = query.Where(w =>
                w.Asset.DistrictId == user.DistrictId);
        }

        if (user.Role.Name == "Technician")
        {
            query = query.Where(w =>
                w.AssignedToId == user.Id);
        }

        return query;
    }

    public async Task<object> GetSummaryAsync(int userId)
    {
        var user = await GetUserAsync(userId);

        var now = DateTime.UtcNow;
        var last30Days = now.AddDays(-30);

        var assets = GetAssets(user);
        var orders = GetOrders(user);

        var openOrders = orders.Where(w =>
            w.Status != WorkOrderStatus.Verified &&
            w.Status != WorkOrderStatus.Cancelled);
        if (user.Role.Name == "Technician")
        {
            var monthStart = new DateTime(
                now.Year, now.Month, 1,
                0, 0, 0, DateTimeKind.Utc);

            return new
            {
                Open = await openOrders.CountAsync(),

                Overdue = await openOrders.CountAsync(w =>
                    w.DueDate < now &&
                    (w.Status == WorkOrderStatus.Open ||
                     w.Status == WorkOrderStatus.Assigned ||
                     w.Status == WorkOrderStatus.InProgress)),

                CompletedThisMonth = await orders.CountAsync(w =>
                    w.CompletedAt >= monthStart &&
                    w.CompletedAt <= now)
            };
        }

        var repairs = await orders
            .Where(w =>
                w.CompletedAt >= last30Days &&
                w.CompletedAt <= now)
            .Select(w => new
            {
                w.CreatedAt,
                w.CompletedAt
            })
            .ToListAsync();

        double averageDays = repairs.Count == 0
            ? 0
            : repairs.Average(w =>
                (w.CompletedAt!.Value - w.CreatedAt).TotalDays);

        return new
        {
            TotalAssets = await assets.CountAsync(
                a => a.Status != AssetStatus.Removed),

            DamagedAssets = await assets.CountAsync(
                a => a.ConditionRating <= 2),

            OpenWorkOrders = await openOrders.CountAsync(),

            OverdueWorkOrders = await openOrders.CountAsync(w =>
                w.DueDate < now &&
                (w.Status == WorkOrderStatus.Open ||
                 w.Status == WorkOrderStatus.Assigned ||
                 w.Status == WorkOrderStatus.InProgress)),

            AverageRepairDays = Math.Round(averageDays, 2)
        };
    }
    public async Task<object> GetMonthlyAsync(int userId)
    {
        var user = await GetUserAsync(userId);

        var now = DateTime.UtcNow;

        var firstMonth = new DateTime(
            now.Year, now.Month, 1,
            0, 0, 0, DateTimeKind.Utc)
            .AddMonths(-5);

        var orders = await GetOrders(user)
            .Where(w =>
                w.CreatedAt >= firstMonth ||
                w.CompletedAt >= firstMonth)
            .Select(w => new
            {
                w.CreatedAt,
                w.CompletedAt
            })
            .ToListAsync();

        return Enumerable.Range(0, 6).Select(i =>
        {
            var start = firstMonth.AddMonths(i);
            var end = start.AddMonths(1);

            return new
            {
                Month = start.ToString("yyyy-MM"),

                Opened = orders.Count(w =>
                    w.CreatedAt >= start &&
                    w.CreatedAt < end),

                Completed = orders.Count(w =>
                    w.CompletedAt >= start &&
                    w.CompletedAt < end)
            };
        }).ToList();
    }

    public async Task<object> GetDamagedByDistrictAsync(int userId)
    {
        var user = await GetUserAsync(userId);

        var damagedAssets = GetAssets(user)
            .Where(a => a.ConditionRating <= 2);

        var districts = dbContext.Districts
            .AsNoTracking();

        if (user.Role.Name == "Inspector")
        {
            districts = districts.Where(d =>
                d.Id == user.DistrictId);
        }

        return await districts
            .OrderBy(d => d.Name)
            .Select(d => new
            {
                District = d.Name,

                DamagedAssets = damagedAssets.Count(a =>
                    a.DistrictId == d.Id)
            })
            .ToListAsync();
    }
}