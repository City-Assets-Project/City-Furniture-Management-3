namespace CityAssets.Core.Entities;

/// <summary>Many-to-many join: Technician (User) and AssetType. Composite key (TechnicianId, AssetTypeId).</summary>
public class TechnicianSpecialty
{
    public int TechnicianId { get; set; }
    public User Technician { get; set; } = null!;

    public int AssetTypeId { get; set; }
    public AssetType AssetType { get; set; } = null!;
}
