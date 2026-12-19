using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.Assets;

/// <summary>FR-12: the visible area of the map and the same filters as the asset list.</summary>
public class AssetMapQuery
{
    [Required, Range(-90, 90)]
    public double? MinLat { get; set; }

    [Required, Range(-90, 90)]
    public double? MaxLat { get; set; }

    [Required, Range(-180, 180)]
    public double? MinLng { get; set; }

    [Required, Range(-180, 180)]
    public double? MaxLng { get; set; }

    public int? AssetTypeId { get; set; }
    public int? DistrictId { get; set; }

    /// <summary>good (rating 4-5), fair (3), poor (1-2) or none (never inspected).</summary>
    [RegularExpression("^(?i)(good|fair|poor|none)$", ErrorMessage = "Condition must be good, fair, poor or none.")]
    public string? Condition { get; set; }
}

/// <summary>One map marker. Condition is good (green), fair (orange), poor (red) or none (grey).</summary>
public record AssetMarkerDto(
    int Id,
    string Code,
    string AssetTypeName,
    string AssetTypeIconName,
    string Street,
    double Latitude,
    double Longitude,
    int? ConditionRating,
    string Condition,
    string Status);