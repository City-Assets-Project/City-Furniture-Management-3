namespace CityAssets.Core.Entities;
public class CitizenReport { public int Id { get; set; } public int? AssetId { get; set; } public double Latitude { get; set; } public double Longitude { get; set; } public string Description { get; set; } = ""; public string? PhotoUrl { get; set; } public string Status { get; set; } = "New"; public DateTime CreatedAt { get; set; } }
