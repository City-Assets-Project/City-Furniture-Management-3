using CityAssets.Api.DTOs.Auth;
using CityAssets.Core.Entities;
using CityAssets.Core.Interfaces;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public enum LoginStatus
{
    Success,
    InvalidCredentials,
    Deactivated
}

public record LoginResult(LoginStatus Status, LoginResponse? Response = null);

public interface IAuthService
{
    Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<CurrentUserDto?> GetCurrentUserAsync(int userId, CancellationToken ct = default);
}

public class AuthService : IAuthService
{
    // A hash of a random string, made once. It is checked when the email does not exist, so a wrong
    // email takes as long as a wrong password and an attacker cannot discover which emails exist.
    private static string? _dummyHash;

    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthService(AppDbContext db, IPasswordHasher passwordHasher, ITokenService tokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResult> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        // Emails are stored in lower case (database check constraint).
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await _db.Users
            .Include(u => u.Role)
            .Include(u => u.District)
            .FirstOrDefaultAsync(u => u.Email == email, ct);

        if (user is null)
        {
            _dummyHash ??= _passwordHasher.Hash(Guid.NewGuid().ToString());
            _passwordHasher.Verify(request.Password, _dummyHash);
            return new LoginResult(LoginStatus.InvalidCredentials);
        }

        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return new LoginResult(LoginStatus.InvalidCredentials);
        }

        // FR-06: a deactivated user cannot log in. Said only after the password is correct.
        if (!user.IsActive)
        {
            return new LoginResult(LoginStatus.Deactivated);
        }

        var (token, expiresAt) = _tokenService.CreateToken(user);
        return new LoginResult(LoginStatus.Success, new LoginResponse(token, expiresAt, ToDto(user)));
    }

    public async Task<CurrentUserDto?> GetCurrentUserAsync(int userId, CancellationToken ct = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.District)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        return user is null ? null : ToDto(user);
    }

    private static CurrentUserDto ToDto(User user) => new(
        user.Id, user.FullName, user.Email, user.PhoneNumber, user.Role.Name, user.DistrictId, user.District?.Name);
}
