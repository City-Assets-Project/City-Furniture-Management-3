using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.WorkOrders;

public sealed class CreateWorkOrderRequest
{
    [Range(1, int.MaxValue)] public int InspectionId { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [Required, MaxLength(2000)] public string Description { get; set; } = string.Empty;
    [Required, MaxLength(20)] public string Priority { get; set; } = "Medium";
    [Required] public DateTimeOffset? DueDate { get; set; }
}

public sealed class AssignWorkOrderRequest
{
    [Range(1, int.MaxValue)] public int TechnicianId { get; set; }
}

public sealed class CompleteWorkOrderRequest
{
    [Required, MaxLength(500)] public string AfterPhotoUrl { get; set; } = string.Empty;
    [Required, Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal? ActualCost { get; set; }
}

public sealed class ReopenWorkOrderRequest
{
    [Required, MaxLength(1000)] public string Reason { get; set; } = string.Empty;
}

public sealed class WorkOrderQuery
{
    [Range(1, int.MaxValue)] public int? AssetId { get; set; }
    [Range(1, int.MaxValue)] public int? DistrictId { get; set; }
    [MaxLength(100)] public string? Search { get; set; }
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public bool? Overdue { get; set; }
    public bool OpenOnly { get; set; }
    public bool CompletedThisMonth { get; set; }
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
}

public record WorkOrderDto(int Id, int AssetId, string AssetCode, int AssetTypeId, string AssetType,
    string District, string Street, string AssetStatus, int? InspectionId, int CreatedById,
    string CreatedByName, int? AssignedToId, string? TechnicianName, string Title, string Description,
    string Priority, string Status, DateTime DueDate, DateTime CreatedAt, DateTime? AssignedAt,
    DateTime? StartedAt, DateTime? CompletedAt, DateTime? VerifiedAt, string? BeforePhotoUrl,
    string? AfterPhotoUrl, decimal? ActualCost, string? ReopenReason, bool IsOverdue,
    double Latitude, double Longitude);

public record EligibleTechnicianDto(int Id, string FullName);
public record WorkOrderMapPoint(int Id, string AssetCode, string Title, string Priority, string Status,
    bool IsOverdue, double Latitude, double Longitude);
