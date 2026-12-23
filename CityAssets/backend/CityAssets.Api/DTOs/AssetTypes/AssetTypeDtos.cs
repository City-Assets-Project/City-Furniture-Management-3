using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.AssetTypes;

/// <summary>FR-07: create or edit an asset type.</summary>
public class AssetTypeRequest
{
    /// <summary>For example Bench, Streetlight, Bin.</summary>
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>2 to 5 letters used in the asset code, e.g. BEN gives BEN-000123. Saved in upper case.</summary>
    [Required, RegularExpression("^[A-Za-z]{2,5}$", ErrorMessage = "Prefix must be 2 to 5 letters.")]
    public string Prefix { get; set; } = string.Empty;

    /// <summary>A Material icon name in lower case, e.g. event_seat, light, delete, signpost.</summary>
    [Required, RegularExpression("^[a-z0-9_]{1,50}$", ErrorMessage = "Icon name must be lower-case letters, digits or _ (a Material icon name).")]
    public string IconName { get; set; } = string.Empty;
}

/// <summary>An asset type. AssetCount = how many assets use it (Removed ones included); a type in use cannot be deleted.</summary>
public record AssetTypeDto(int Id, string Name, string Prefix, string IconName, int AssetCount);
