using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.Districts;

/// <summary>FR-08: create or rename a district.</summary>
public class DistrictRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
}

/// <summary>A district. AssetCount and UserCount show what uses it; a district in use cannot be deleted.</summary>
public record DistrictDto(int Id, string Name, int AssetCount, int UserCount);
