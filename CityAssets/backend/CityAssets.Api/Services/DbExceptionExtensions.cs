using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CityAssets.Api.Services;

public static class DbExceptionExtensions
{
    /// <summary>
    /// True when PostgreSQL refused the save because of a unique index (e.g. two requests created
    /// the same name at the same moment). Turn it into 409 Conflict.
    /// </summary>
    public static bool IsUniqueViolation(this DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
