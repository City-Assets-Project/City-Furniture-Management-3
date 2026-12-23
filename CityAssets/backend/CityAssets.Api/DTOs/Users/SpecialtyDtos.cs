using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.Users;

/// <summary>FR-09: the full list of asset types a technician can repair. It replaces the current list; send [] to clear it.</summary>
public class SetSpecialtiesRequest
{
    /// <summary>Required: a request without this field is refused, so a mistake cannot clear the list by accident.</summary>
    [Required]
    public List<int>? AssetTypeIds { get; set; }
}

/// <summary>One specialty: an asset type the technician can repair.</summary>
public record SpecialtyDto(int AssetTypeId, string Name, string Prefix, string IconName);
