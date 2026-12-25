using CityAssets.Core.Entities;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface INotificationService
{
    Task<List<Notification>> GetAllAsync(int userId, CancellationToken ct);
    Task<int> GetUnreadCountAsync(int userId, CancellationToken ct);
    Task<bool> MarkAsReadAsync(int userId, int notificationId, CancellationToken ct);
    Task MarkAllAsReadAsync(int userId, CancellationToken ct);
}

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;

    public NotificationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Notification>> GetAllAsync(
    int userId,
    CancellationToken ct)
    {
        return await _db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<int> GetUnreadCountAsync(
    int userId,
    CancellationToken ct)
    {
        return await _db.Notifications
            .CountAsync(n => n.UserId == userId && !n.IsRead, ct);
    }

    public async Task<bool> MarkAsReadAsync(
    int userId,
    int notificationId,
    CancellationToken ct)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(
                n => n.Id == notificationId && n.UserId == userId,
                ct);

        if (notification is null)
            return false;

        notification.IsRead = true;

        await _db.SaveChangesAsync(ct);

        return true;
    }

    public async Task MarkAllAsReadAsync(
    int userId,
    CancellationToken ct)
    {
        await _db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(n => n.IsRead, true),
                ct);
    }
}