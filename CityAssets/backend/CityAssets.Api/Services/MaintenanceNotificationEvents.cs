using CityAssets.Core.Entities;
using CityAssets.Infrastructure.Data;

namespace CityAssets.Api.Services;

/// <summary>Integration seam for Person 4: implement and register an observer to deliver email after commit.
/// An empty observer list is valid until the notification PR is merged.</summary>
public interface IMaintenanceNotificationObserver
{
    Task OnCommittedAsync(IReadOnlyList<Notification> notifications, CancellationToken ct);
}

public sealed class MaintenanceNotificationEvents(AppDbContext db,
    IEnumerable<IMaintenanceNotificationObserver> observers, ILogger<MaintenanceNotificationEvents> logger)
{
    private readonly List<Notification> _pending = new();

    public void Add(int userId, int orderId, string title, string message)
    {
        var item = new Notification { UserId = userId, Title = title, Message = message,
            Link = $"/work-orders/{orderId}", IsRead = false, CreatedAt = DateTime.UtcNow };
        db.Notifications.Add(item);
        _pending.Add(item);
    }

    public async Task FinishAsync(bool committed)
    {
        var items = _pending.ToArray();
        _pending.Clear();
        if (!committed || items.Length == 0) return;
        foreach (var observer in observers)
        {
            try { await observer.OnCommittedAsync(items, CancellationToken.None); }
            catch (Exception ex) { logger.LogWarning(ex, "Maintenance notification delivery failed after commit."); }
        }
    }
}
