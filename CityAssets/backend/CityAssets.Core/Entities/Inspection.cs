namespace CityAssets.Core.Entities;
public class Inspection { public int Id { get; set; } public int AssetId { get; set; } public int InspectorId { get; set; } public int ConditionRating { get; set; } public string? Notes { get; set; } public string? PhotoUrl { get; set; } public DateTime InspectedAt { get; set; } }
