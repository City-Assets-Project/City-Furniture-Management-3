namespace CityAssets.Core.Entities;

/// <summary>Extra feature (brief 10.1): who did what and when.</summary>
public class AuditLog
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>e.g. "RoleChanged", "AssetRetired", "WorkOrderVerified".</summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>e.g. "User", "Asset", "WorkOrder".</summary>
    public string EntityName { get; set; } = string.Empty;
    public int EntityId { get; set; }

    public string? Details { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
