using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CityAssets.Infrastructure.Data.Seed;

/// <summary>
/// Runs on startup (brief section 4). Roles are always ensured; the demo data is added
/// only when the database has no users yet, so restarting the API never duplicates it.
/// </summary>
public static class DbSeeder
{
    // Demo logins, also listed in README.md. Development data only.
    public const string AdminPassword = "Admin@123";
    public const string InspectorPassword = "Inspector@123";
    public const string TechnicianPassword = "Technician@123";

    public static async Task SeedAsync(AppDbContext db, ILogger logger, CancellationToken ct = default)
    {
        await SeedRolesAsync(db, ct);

        if (await db.Users.AnyAsync(ct))
        {
            logger.LogInformation("Seed: users already exist, demo data skipped.");
            return;
        }

        var roles = await db.Roles.ToDictionaryAsync(r => r.Name, ct);
        var data = new DemoData(roles, DateTime.UtcNow);
        data.Build();

        // Both saves succeed or neither does.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        db.Districts.AddRange(data.Districts);
        db.AssetTypes.AddRange(data.AssetTypes);
        db.Users.AddRange(data.Users);
        db.Assets.AddRange(data.Assets);
        db.Inspections.AddRange(data.Inspections);
        db.WorkOrders.AddRange(data.WorkOrders);
        db.CitizenReports.AddRange(data.CitizenReports);
        await db.SaveChangesAsync(ct);

        // Notification links need the work order Id, which exists only after the first save.
        foreach (var (notification, workOrder) in data.Notifications)
        {
            notification.Link = $"/work-orders/{workOrder.Id}";
            db.Notifications.Add(notification);
        }
        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);

        logger.LogInformation(
            "Seed: {Users} users, {Types} asset types, {Districts} districts, {Assets} assets, " +
            "{Inspections} inspections, {WorkOrders} work orders, {Notifications} notifications, {Reports} citizen reports.",
            data.Users.Count, data.AssetTypes.Count, data.Districts.Count, data.Assets.Count,
            data.Inspections.Count, data.WorkOrders.Count, data.Notifications.Count, data.CitizenReports.Count);
    }

    private static async Task SeedRolesAsync(AppDbContext db, CancellationToken ct)
    {
        var existing = await db.Roles.Select(r => r.Name).ToListAsync(ct);
        foreach (var name in RoleNames.All.Except(existing))
        {
            db.Roles.Add(new Role { Name = name });
        }
        await db.SaveChangesAsync(ct);
    }
}
