using CityAssets.Core.Enums;

namespace CityAssets.Core.Entities;

public class WorkOrder
{
    public int Id { get; set; }

    public int AssetId { get; set; }
    public Asset Asset { get; set; } = null!;

    /// <summary>The inspection this order was created from (one-to-one). Null only for orders made from a citizen report.</summary>
    public int? InspectionId { get; set; }
    public Inspection? Inspection { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Medium;
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Open;

    /// <summary>The inspector or admin who created the order (notified when it is completed).</summary>
    public int CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;

    /// <summary>The technician. Required from Assigned onwards (checked by the database).</summary>
    public int? AssignedToId { get; set; }
    public User? AssignedTo { get; set; }

    public DateTime DueDate { get; set; }

    // Timeline, all UTC. CreatedAt -> CompletedAt is the repair time on the dashboard (FR-25).
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AssignedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? VerifiedAt { get; set; }

    /// <summary>Required to complete the order.</summary>
    public string? AfterPhotoUrl { get; set; }

    /// <summary>decimal(18,2). Required to complete the order.</summary>
    public decimal? ActualCost { get; set; }

    /// <summary>Set when an inspector or admin reopens a completed order.</summary>
    public string? ReopenReason { get; set; }
}
