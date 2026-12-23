using System.IdentityModel.Tokens.Jwt;

namespace CityAssets.Api.Security;

/// <summary>Claim names inside our JWT. Short standard names, so the token is easy to read on jwt.io.</summary>
public static class AppClaims
{
    public const string UserId = JwtRegisteredClaimNames.Sub;
    public const string Email = JwtRegisteredClaimNames.Email;
    public const string Name = JwtRegisteredClaimNames.Name;
    public const string Role = "role";
    public const string DistrictId = "district_id";
}
