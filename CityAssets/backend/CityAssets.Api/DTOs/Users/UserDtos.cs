using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.Users;

/// <summary>FR-01: what the admin fills in to create a staff account.</summary>
public class CreateUserRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Digits, spaces, an optional leading +. Example: +962791234567</summary>
    [Required, RegularExpression(@"^\+?[0-9 ]{7,20}$", ErrorMessage = "Phone must be 7 to 20 digits, optionally starting with +.")]
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>Admin, Inspector or Technician.</summary>
    [Required]
    public string Role { get; set; } = string.Empty;

    /// <summary>Required for inspectors (their dashboard is limited to it).</summary>
    public int? DistrictId { get; set; }

    /// <summary>Initial password. The user changes it later from their profile (FR-05).</summary>
    [Required, StringLength(100, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one digit.")]
    public string Password { get; set; } = string.Empty;
}

public record UserDto(
    int Id,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role,
    int? DistrictId,
    string? DistrictName,
    bool IsActive,
    DateTime CreatedAt);

public record RoleDto(int Id, string Name);
