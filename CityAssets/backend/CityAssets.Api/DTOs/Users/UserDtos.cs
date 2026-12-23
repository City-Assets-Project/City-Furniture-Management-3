using System.ComponentModel.DataAnnotations;
using CityAssets.Api.DTOs;

namespace CityAssets.Api.DTOs.Users;

/// <summary>FR-01: what the admin fills in to create a staff account.</summary>
public class CreateUserRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Digits, spaces, an optional leading +. Example: +962791234567</summary>
    [Required, RegularExpression(ValidationRules.PhonePattern, ErrorMessage = ValidationRules.PhoneMessage)]
    public string PhoneNumber { get; set; } = string.Empty;

    /// <summary>Admin, Inspector or Technician.</summary>
    [Required]
    public string Role { get; set; } = string.Empty;

    /// <summary>Required for inspectors (their dashboard is limited to it).</summary>
    public int? DistrictId { get; set; }

    /// <summary>Initial password. The user changes it later from their profile (FR-05).</summary>
    [Required, StringLength(ValidationRules.PasswordMaxLength, MinimumLength = ValidationRules.PasswordMinLength)]
    [RegularExpression(ValidationRules.PasswordPattern, ErrorMessage = ValidationRules.PasswordMessage)]
    public string Password { get; set; } = string.Empty;
}

/// <summary>FR-06: search and filters for the users list. All optional.</summary>
public class UserQuery
{
    /// <summary>Part of the full name, email or phone number (not case sensitive).</summary>
    [MaxLength(100)]
    public string? Search { get; set; }

    /// <summary>Admin, Inspector or Technician.</summary>
    public string? Role { get; set; }

    public int? DistrictId { get; set; }

    /// <summary>true = only active, false = only deactivated, empty = both.</summary>
    public bool? IsActive { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}

/// <summary>FR-06: change a user's role.</summary>
public class ChangeRoleRequest
{
    /// <summary>Admin, Inspector or Technician.</summary>
    [Required]
    public string Role { get; set; } = string.Empty;

    /// <summary>Needed when the new role is Inspector and the user has no district yet.</summary>
    public int? DistrictId { get; set; }
}

/// <summary>FR-06: deactivate (false) or reactivate (true) an account.</summary>
public class ChangeStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }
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
