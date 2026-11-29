using System.ComponentModel.DataAnnotations;

namespace CityAssets.Api.DTOs.Profile;

/// <summary>FR-05: what a user can change in their own profile. Email, role and district are managed by the Admin.</summary>
public class UpdateProfileRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, RegularExpression(ValidationRules.PhonePattern, ErrorMessage = ValidationRules.PhoneMessage)]
    public string PhoneNumber { get; set; } = string.Empty;
}

/// <summary>FR-05: change your own password.</summary>
public class ChangePasswordRequest
{
    [Required, MaxLength(ValidationRules.PasswordMaxLength)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(ValidationRules.PasswordMaxLength, MinimumLength = ValidationRules.PasswordMinLength)]
    [RegularExpression(ValidationRules.PasswordPattern, ErrorMessage = ValidationRules.PasswordMessage)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword), ErrorMessage = "The new password and its confirmation do not match.")]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}
