namespace CityAssets.Api.DTOs;

/// <summary>Validation rules shared by several requests, so they are the same everywhere.</summary>
public static class ValidationRules
{
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 100;

    /// <summary>At least one letter and one digit.</summary>
    public const string PasswordPattern = @"^(?=.*[A-Za-z])(?=.*\d).+$";
    public const string PasswordMessage = "Password must contain at least one letter and one digit.";

    /// <summary>7 to 20 digits or spaces, optionally starting with +. Example: +962791234567</summary>
    public const string PhonePattern = @"^\+?[0-9 ]{7,20}$";
    public const string PhoneMessage = "Phone must be 7 to 20 digits, optionally starting with +.";
}
