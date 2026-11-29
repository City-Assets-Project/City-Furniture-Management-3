using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.Auth;

public class LoginRequest
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>What Angular stores after login: the token, when it expires, and who is logged in.</summary>
public record LoginResponse(string Token, DateTime ExpiresAt, CurrentUserDto User);

public record CurrentUserDto(
    int Id,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role,
    int? DistrictId,
    string? DistrictName);
