using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Users;
using CityAssets.Core.Constants;
using CityAssets.Core.Entities;
using CityAssets.Core.Enums;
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
    Task<PagedResult<UserDto>> ListAsync(UserQuery query, CancellationToken ct = default);
    Task<ServiceResult<UserDto>> ChangeRoleAsync(int id, ChangeRoleRequest request, int actingUserId, CancellationToken ct = default);
    Task<ServiceResult<UserDto>> SetActiveAsync(int id, bool isActive, int actingUserId, CancellationToken ct = default);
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

    // ---------- FR-01: create ----------

    public async Task<ServiceResult<UserDto>> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var role = await FindRoleAsync(request.Role, ct);
        if (role is null)
        {
            return InvalidRole();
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
        var user = await UsersWithRoleAndDistrict().AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        return user is null ? null : ToDto(user);
    }

    public Task<List<RoleDto>> GetRolesAsync(CancellationToken ct = default) =>
        _db.Roles.AsNoTracking().OrderBy(r => r.Id).Select(r => new RoleDto(r.Id, r.Name)).ToListAsync(ct);

    // ---------- FR-06: list and search ----------

    public async Task<PagedResult<UserDto>> ListAsync(UserQuery query, CancellationToken ct = default)
    {
        var users = UsersWithRoleAndDistrict().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // ILIKE = case-insensitive LIKE in PostgreSQL. % and _ typed by the user are matched literally.
            var pattern = "%" + EscapeLike(query.Search.Trim()) + "%";
            users = users.Where(u =>
                EF.Functions.ILike(u.FullName, pattern) ||
                EF.Functions.ILike(u.Email, pattern) ||
                EF.Functions.ILike(u.PhoneNumber, pattern));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            users = users.Where(u => u.Role.Name == query.Role.Trim());
        }

        if (query.DistrictId is int districtId)
        {
            users = users.Where(u => u.DistrictId == districtId);
        }

        if (query.IsActive is bool isActive)
        {
            users = users.Where(u => u.IsActive == isActive);
        }

        var total = await users.CountAsync(ct);
        var page = await users
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<UserDto>(page.Select(ToDto).ToList(), total, query.Page, query.PageSize);
    }

    // ---------- FR-06: change role ----------

    public async Task<ServiceResult<UserDto>> ChangeRoleAsync(int id, ChangeRoleRequest request, int actingUserId, CancellationToken ct = default)
    {
        var user = await UsersWithRoleAndDistrict().Include(u => u.Specialties).FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return NotFound(id);
        }

        // An admin cannot lock themselves out of the admin pages.
        if (user.Id == actingUserId)
        {
            return ServiceResult<UserDto>.Fail(ServiceError.Validation, "You cannot change your own role.");
        }

        var newRole = await FindRoleAsync(request.Role, ct);
        if (newRole is null)
        {
            return InvalidRole();
        }

        if (request.DistrictId is int districtId)
        {
            var district = await _db.Districts.FirstOrDefaultAsync(d => d.Id == districtId, ct);
            if (district is null)
            {
                return ServiceResult<UserDto>.Fail(ServiceError.Validation, $"District {districtId} does not exist.");
            }
            user.District = district;
        }

        if (newRole.Name == RoleNames.Inspector && user.District is null)
        {
            return ServiceResult<UserDto>.Fail(ServiceError.Validation, "An inspector must have a district. Send a districtId.");
        }

        if (user.Role.Name == RoleNames.Technician && newRole.Name != RoleNames.Technician)
        {
            // A technician who is assigned to work in progress must finish it first.
            var hasActiveWork = await _db.WorkOrders.AnyAsync(w =>
                w.AssignedToId == user.Id &&
                (w.Status == WorkOrderStatus.Assigned || w.Status == WorkOrderStatus.InProgress), ct);
            if (hasActiveWork)
            {
                return ServiceResult<UserDto>.Fail(ServiceError.Conflict,
                    "This technician has assigned or in-progress work orders. They must be completed first.");
            }

            // Specialties only make sense for technicians (FR-09).
            user.Specialties.Clear();
        }

        user.Role = newRole;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<UserDto>.Success(ToDto(user));
    }

    // ---------- FR-06: deactivate / reactivate ----------

    public async Task<ServiceResult<UserDto>> SetActiveAsync(int id, bool isActive, int actingUserId, CancellationToken ct = default)
    {
        var user = await UsersWithRoleAndDistrict().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return NotFound(id);
        }

        if (user.Id == actingUserId && !isActive)
        {
            return ServiceResult<UserDto>.Fail(ServiceError.Validation, "You cannot deactivate your own account.");
        }

        // A deactivated user cannot log in, and their current token stops working on the next request.
        user.IsActive = isActive;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<UserDto>.Success(ToDto(user));
    }

    // ---------- helpers ----------

    private IQueryable<User> UsersWithRoleAndDistrict() =>
        _db.Users.Include(u => u.Role).Include(u => u.District);

    private Task<Role?> FindRoleAsync(string name, CancellationToken ct) =>
        _db.Roles.FirstOrDefaultAsync(r => r.Name == name.Trim(), ct);

    private static ServiceResult<UserDto> InvalidRole() =>
        ServiceResult<UserDto>.Fail(ServiceError.Validation, $"Role must be one of: {string.Join(", ", RoleNames.All)}.");

    private static ServiceResult<UserDto> NotFound(int id) =>
        ServiceResult<UserDto>.Fail(ServiceError.NotFound, $"User {id} does not exist.");

    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private static UserDto ToDto(User user) => new(
        user.Id, user.FullName, user.Email, user.PhoneNumber, user.Role.Name,
        user.DistrictId, user.District?.Name, user.IsActive, user.CreatedAt);
}
