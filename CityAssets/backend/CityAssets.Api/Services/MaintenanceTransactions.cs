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
        // Npgsql wraps serialization failures (40001) in an InvalidOperationException, so look at every inner exception.
        catch (Exception ex) when (IsConflict(ex))
        {
            return Conflict<T>();
        }
    }
    private static bool IsConflict(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
        {
            if (ex is PostgresException { SqlState: "23505" or "40001" or "40P01" }) return true;
        }
        return false;
    }
    private static ServiceResult<T> Conflict<T>() => ServiceResult<T>.Fail(ServiceError.Conflict,
        "The record changed or an open work order already exists. Refresh and try again.");
}
