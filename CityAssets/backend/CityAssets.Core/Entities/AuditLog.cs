namespace CityAssets.Core.Entities;
public class AuditLog { public int Id { get; set; } public int UserId { get; set; } public string Action { get; set; } = ""; public string EntityName { get; set; } = ""; public int EntityId { get; set; } public string? Details { get; set; } public DateTime Timestamp { get; set; } }
