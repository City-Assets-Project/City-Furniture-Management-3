namespace CityAssets.Core.Entities;

public class AssetType
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>Upper-case prefix used in the asset code, e.g. "BEN" gives BEN-000123.</summary>
    public string Prefix { get; set; } = string.Empty;

    public string IconName { get; set; } = string.Empty;

    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    public ICollection<TechnicianSpecialty> TechnicianSpecialties { get; set; } = new List<TechnicianSpecialty>();
}
