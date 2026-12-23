namespace CityAssets.Core.Entities;

public class Inspection
{
    public int Id { get; set; }

    public int AssetId { get; set; }
    public Asset Asset { get; set; } = null!;

    public int InspectorId { get; set; }
    public User Inspector { get; set; } = null!;

    /// <summary>1 (broken) to 5 (excellent).</summary>
    public int ConditionRating { get; set; }

    public string? Notes { get; set; }

    /// <summary>Required when ConditionRating is 2 or below (checked by the database).</summary>
    public string? PhotoUrl { get; set; }

    public DateTime InspectedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Optional one-to-one: the work order created from this inspection.</summary>
    public WorkOrder? WorkOrder { get; set; }
}
