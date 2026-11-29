namespace CityAssets.Api.Security;

/// <summary>The "Jwt" section of the configuration. Key comes from user secrets, never from Git.</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 signing key: at least 32 characters.</summary>
    public string Key { get; set; } = string.Empty;

    public string Issuer { get; set; } = "CityAssets";
    public string Audience { get; set; } = "CityAssets";

    /// <summary>How long a token is valid. Angular sends the user back to login after this (FR-03).</summary>
    public int ExpiryMinutes { get; set; } = 120;
}
