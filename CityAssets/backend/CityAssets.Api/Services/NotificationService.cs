using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface INotificationService
{
    Task<PagedResult<NotificationDto>> ListAsync(NotificationQuery query, int userId, CancellationToken ct);
    Task<int> UnreadCountAsync(int userId, CancellationToken ct);
    Task<ServiceResult<bool>> MarkReadAsync(int id, int userId, CancellationToken ct);
    Task MarkAllReadAsync(int userId, CancellationToken ct);
}

/// <summary>FR-22. The user id always comes from the token, so a user only ever sees their own notifications.</summary>
public sealed class NotificationService(AppDbContext db) : INotificationService
{
    public async Task<PagedResult<NotificationDto>> ListAsync(NotificationQuery query, int userId, CancellationToken ct)
    {
        var q = db.Notifications.AsNoTracking().Where(n => n.UserId == userId && (!query.UnreadOnly || !n.IsRead));
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(n => n.CreatedAt).ThenByDescending(n => n.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(n => new NotificationDto(n.Id, n.Title, n.Message, n.Link, n.IsRead, n.CreatedAt)).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }

    public Task<int> UnreadCountAsync(int userId, CancellationToken ct) =>
        db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead, ct);

    public async Task<ServiceResult<bool>> MarkReadAsync(int id, int userId, CancellationToken ct)
    {
        var changed = await db.Notifications.Where(n => n.Id == id && n.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);
        return changed == 0
            ? ServiceResult<bool>.Fail(ServiceError.NotFound, "Notification not found.")
            : ServiceResult<bool>.Success(true);
    }

    public Task MarkAllReadAsync(int userId, CancellationToken ct) =>
        db.Notifications.Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), ct);
}
