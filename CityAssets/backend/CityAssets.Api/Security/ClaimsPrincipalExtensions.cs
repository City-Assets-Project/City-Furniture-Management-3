using System.Security.Claims;

namespace CityAssets.Api.Security;

/// <summary>
/// Read the logged-in user from a controller: User.GetUserId(), User.GetRole(), User.GetDistrictId().
/// Use these in every feature instead of trusting ids sent by the client.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user) =>
        int.Parse(user.FindFirstValue(AppClaims.UserId)
                  ?? throw new InvalidOperationException("The request has no logged-in user."));

    public static string GetRole(this ClaimsPrincipal user) =>
        user.FindFirstValue(AppClaims.Role) ?? string.Empty;

    public static int? GetDistrictId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(AppClaims.DistrictId), out var id) ? id : null;
}
