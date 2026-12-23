using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.Inspections;

public sealed class CreateInspectionRequest
{
    [Range(1, int.MaxValue)] public int AssetId { get; set; }
    [Range(1, 5)] public int ConditionRating { get; set; }
    [MaxLength(2000)] public string? Notes { get; set; }
    [MaxLength(500)] public string? PhotoUrl { get; set; }
}

public record InspectionAssetDto(int Id, string Code, int AssetTypeId, string AssetType,
    string District, string Street, string Status, int? ConditionRating, string? PhotoUrl,
    double Latitude, double Longitude);

public record InspectionDto(int Id, int AssetId, string AssetCode, int InspectorId,
    string InspectorName, int ConditionRating, string? Notes, string? PhotoUrl,
    DateTime InspectedAt, int? WorkOrderId, bool CanCreateWorkOrder);
