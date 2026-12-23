using System.ComponentModel.DataAnnotations;
using CityAssets.Core.Enums;

namespace CityAssets.Api.DTOs.Assets;

/// <summary>FR-11: what the asset list can be filtered, searched and sorted by. Everything is optional.</summary>
public class AssetQuery
{
    /// <summary>Part of the asset code or the street (not case sensitive).</summary>
    [MaxLength(100)]
    public string? Search { get; set; }

    public int? AssetTypeId { get; set; }
    public int? DistrictId { get; set; }

    /// <summary>Active, UnderMaintenance or Removed. Without it, Removed assets are left out.</summary>
    public AssetStatus? Status { get; set; }

    /// <summary>good (rating 4-5), fair (3), poor (1-2) or none (never inspected). Same groups as the map colours.</summary>
    [RegularExpression("^(?i)(good|fair|poor|none)$", ErrorMessage = "Condition must be good, fair, poor or none.")]
    public string? Condition { get; set; }

    /// <summary>code or lastInspected.</summary>
    [RegularExpression("^(?i)(code|lastInspected)$", ErrorMessage = "SortBy must be code or lastInspected.")]
    public string SortBy { get; set; } = "code";

    /// <summary>asc or desc.</summary>
    [RegularExpression("^(?i)(asc|desc)$", ErrorMessage = "SortDir must be asc or desc.")]
    public string SortDir { get; set; } = "asc";

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}