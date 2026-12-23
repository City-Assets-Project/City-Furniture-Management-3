namespace CityAssets.Core.Constants;

/// <summary>The three roles from brief section 2. Use these names in [Authorize(Roles = ...)].</summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Inspector = "Inspector";
    public const string Technician = "Technician";

    public static readonly string[] All = { Admin, Inspector, Technician };
}
