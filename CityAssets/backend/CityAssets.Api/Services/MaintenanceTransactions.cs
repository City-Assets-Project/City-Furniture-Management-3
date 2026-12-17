using System.Data;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CityAssets.Api.Services;

/// <summary>One transaction per workflow write. No partial asset/order/notification updates.</summary>
internal static class MaintenanceTransactions
{
    public static async Task<ServiceResult<T>> WriteAsync<T>(AppDbContext db,
        Func<Task<ServiceResult<T>>> operation, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var result = await operation();
            if (result.IsSuccess) await tx.CommitAsync(ct);
            else await tx.RollbackAsync(ct);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict<T>();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && IsConflict(pg))
        {
            return Conflict<T>();
        }
        catch (PostgresException ex) when (IsConflict(ex))
        {
            return Conflict<T>();
        }
    }
    private static bool IsConflict(PostgresException ex) => ex.SqlState is "23505" or "40001" or "40P01";
    private static ServiceResult<T> Conflict<T>() => ServiceResult<T>.Fail(ServiceError.Conflict,
        "The record changed or an open work order already exists. Refresh and try again.");
}
