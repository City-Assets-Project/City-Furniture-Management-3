using CityAssets.Api.DTOs.Auth;
using CityAssets.Api.DTOs.Profile;
using CityAssets.Core.Interfaces;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IProfileService
{
    Task<ServiceResult<CurrentUserDto>> UpdateAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default);
    Task<ServiceResult<bool>> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default);
}

/// <summary>FR-05. The user id always comes from the token, so a user can only change their own profile.</summary>
public class ProfileService : IProfileService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;

    public ProfileService(AppDbContext db, IPasswordHasher passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task<ServiceResult<CurrentUserDto>> UpdateAsync(int userId, UpdateProfileRequest request, CancellationToken ct = default)
    {
        var user = await _db.Users.Include(u => u.Role).Include(u => u.District).FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return ServiceResult<CurrentUserDto>.Fail(ServiceError.NotFound, "Your account no longer exists.");
        }

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();
        await _db.SaveChangesAsync(ct);

        return ServiceResult<CurrentUserDto>.Success(new CurrentUserDto(
            user.Id, user.FullName, user.Email, user.PhoneNumber, user.Role.Name, user.DistrictId, user.District?.Name));
    }

    public async Task<ServiceResult<bool>> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null)
        {
            return ServiceResult<bool>.Fail(ServiceError.NotFound, "Your account no longer exists.");
        }

        // The current password proves it is really the user, not someone using a forgotten open session.
        if (!_passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            return ServiceResult<bool>.Fail(ServiceError.Validation, "The current password is wrong.");
        }

        if (request.NewPassword == request.CurrentPassword)
        {
            return ServiceResult<bool>.Fail(ServiceError.Validation, "The new password must be different from the current one.");
        }

        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<bool>.Success(true);
    }
}
