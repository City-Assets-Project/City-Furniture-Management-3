using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CityAssets.Core.Enums;

namespace CityAssets.Api.DTOs.Operations;

// ---------- FR-22: notifications ----------

public sealed class NotificationQuery
{
    public bool UnreadOnly { get; set; }
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
}

public record NotificationDto(int Id, string Title, string Message, string? Link, bool IsRead, DateTime CreatedAt);
public record UnreadCountDto(int Count);

// ---------- FR-25: dashboard ----------

/// <summary>Home page numbers. Admin: the whole city. Inspector: their district. Technician: their own orders (asset numbers are null).</summary>
public record DashboardDto(string Scope, int? TotalAssets, int? AssetsUnderMaintenance, ConditionCountsDto? Conditions,
    int OpenOrders, int OverdueOrders, int AssignedOrders, int InProgressOrders, int AwaitingVerification,
    int? NewCitizenReports, IReadOnlyList<DashboardOrderDto> DueNext, double? AverageRepairDays,
    int CompletedThisMonth, IReadOnlyList<DashboardMonthDto> MonthlyOrders,
    IReadOnlyList<DamagedDistrictDto> DamagedByDistrict);
public record ConditionCountsDto(int Good, int Fair, int Poor, int NotInspected);
public record DashboardOrderDto(int Id, string Title, string AssetCode, string Priority, string Status, DateTime DueDate, bool IsOverdue);
public record DashboardMonthDto(int Year, int Month, int Opened, int Completed);
public record DamagedDistrictDto(int DistrictId, string Name, int Damaged);

// ---------- FR-26 to FR-28: reports ----------

public sealed class ReportQuery
{
    /// <summary>First day, on the date the order was created. Default: six months ago.</summary>
    public DateOnly? From { get; set; }
    /// <summary>Last day, included. Default: today.</summary>
    public DateOnly? To { get; set; }
}

public record MaintenanceReportDto(DateOnly From, DateOnly To, int TotalOrders, int FinishedOrders, int OverdueOrders,
    decimal TotalCost, double? AverageRepairDays, IReadOnlyList<ReportCountDto> ByStatus, IReadOnlyList<ReportCountDto> ByPriority,
    IReadOnlyList<ReportGroupDto> ByDistrict, IReadOnlyList<ReportGroupDto> ByAssetType,
    IReadOnlyList<ReportGroupDto> ByTechnician, IReadOnlyList<ReportMonthDto> ByMonth);
public record ReportCountDto(string Name, int Orders);
public record ReportGroupDto(string Name, int Orders, int Finished, decimal Cost, double? AverageRepairDays);
public record ReportMonthDto(int Year, int Month, int Orders, decimal Cost);

// ---------- Audit log ----------

public sealed class AuditLogQuery
{
    /// <summary>Part of the person's name or of the details.</summary>
    [MaxLength(100)] public string? Search { get; set; }
    /// <summary>User, Asset, AssetType, District, WorkOrder or CitizenReport.</summary>
    [MaxLength(50)] public string? EntityName { get; set; }
    [MaxLength(100)] public string? User { get; set; }
    [MaxLength(100)] public string? Action { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
}

public record AuditLogDto(int Id, DateTime Timestamp, string UserName, string Action, string EntityName, int EntityId, string? Details);

// ---------- Citizen reports ----------

public sealed class CitizenReportQuery
{
    public CitizenReportStatus? Status { get; set; }
    [Range(1, 1000000)] public int Page { get; set; } = 1;
    [Range(1, 100)] public int PageSize { get; set; } = 20;
}

public sealed class SubmitCitizenReportRequest
{
    [MaxLength(30)] public string? AssetCode { get; set; }
    [Range(-90d, 90d)] public double? Latitude { get; set; }
    [Range(-180d, 180d)] public double? Longitude { get; set; }
    [Required, MaxLength(500)] public string Description { get; set; } = string.Empty;
    [Required] public IFormFile? Photo { get; set; }
}

public record ReportAssetDto(string Code, string Type, string Street);
public record CitizenReportReceipt(int Id);

public sealed class ConvertCitizenReportRequest
{
    /// <summary>Required when the citizen did not scan a tag. Ignored when the report already has an asset.</summary>
    [Range(1, int.MaxValue)] public int? AssetId { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    /// <summary>Low, Medium, High or Urgent.</summary>
    [Required, EnumDataType(typeof(WorkOrderPriority)), JsonConverter(typeof(JsonStringEnumConverter))]
    public WorkOrderPriority? Priority { get; set; }
    [Required] public DateTimeOffset? DueDate { get; set; }
}

public record CitizenReportDto(int Id, int? AssetId, string? AssetCode, double Latitude, double Longitude,
    string Description, string? PhotoUrl, string Status, int? WorkOrderId, DateTime CreatedAt);
