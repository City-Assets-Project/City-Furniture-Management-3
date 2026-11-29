namespace CityAssets.Core.Entities;

public class District
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    public ICollection<Asset> Assets { get; set; } = new List<Asset>();
    public ICollection<User> Users { get; set; } = new List<User>();
}
