using CityAssets.Api.DTOs.Users;
using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using CityAssets.Core.Interfaces;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CityAssets.Api.Services;

public interface IUserService
{
    Task<ServiceResult<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<RoleDto>> GetRolesAsync(CancellationToken ct = default);
}

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _passwordHasher;

    public UserService(AppDbContext db, IPasswordHasher passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    public async Task<ServiceResult<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == request.Role.Trim(), ct);
        if (role is null)
        {
            return ServiceResult<UserDto>.Fail(ServiceError.Validation,
                $"Role must be one of: {string.Join(", ", RoleNames.All)}.");
        }

        District? district = null;
        if (request.DistrictId is int districtId)
        {
            district = await _db.Districts.FirstOrDefaultAsync(d => d.Id == districtId, ct);
            if (district is null)
            {
                return ServiceResult<UserDto>.Fail(ServiceError.Validation, $"District {districtId} does not exist.");
            }
        }
        else if (role.Name == RoleNames.Inspector)
        {
            return ServiceResult<UserDto>.Fail(ServiceError.Validation, "An inspector must have a district.");
        }

        // FR-01: email must be unique.
        if (await _db.Users.AnyAsync(u => u.Email == email, ct))
        {
            return ServiceResult<UserDto>.Fail(ServiceError.Conflict, $"A user with the email {email} already exists.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = role,
            District = district,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };
        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two admins created the same email at the same moment: the unique index catches it.
            return ServiceResult<UserDto>.Fail(ServiceError.Conflict, $"A user with the email {email} already exists.");
        }

        return ServiceResult<UserDto>.Success(ToDto(user));
    }

    public async Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Include(u => u.Role)
            .Include(u => u.District)
            .FirstOrDefaultAsync(u => u.Id == id, ct);

        return user is null ? null : ToDto(user);
    }

    public Task<List<RoleDto>> GetRolesAsync(CancellationToken ct = default) =>
        _db.Roles.AsNoTracking().OrderBy(r => r.Id).Select(r => new RoleDto(r.Id, r.Name)).ToListAsync(ct);

    private static UserDto ToDto(User user) => new(
        user.Id, user.FullName, user.Email, user.PhoneNumber, user.Role.Name,
        user.DistrictId, user.District?.Name, user.IsActive, user.CreatedAt);
}
