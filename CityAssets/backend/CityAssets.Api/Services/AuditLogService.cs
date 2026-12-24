using CityAssets.Api.DTOs;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CityAssets.Api.Services;

public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> ListAsync(AuditLogQuery query, CancellationToken ct);
}

/// <summary>Reads the audit log. Entries are written by <see cref="Security.AuditAttribute"/> and never changed.</summary>
public sealed class AuditLogService(AppDbContext db) : IAuditLogService
{
    public async Task<PagedResult<AuditLogDto>> ListAsync(AuditLogQuery query, CancellationToken ct)
    {
        var q = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var text = query.Search.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
            q = q.Where(a => EF.Functions.ILike(a.User.FullName, $"%{text}%") || EF.Functions.ILike(a.Details!, $"%{text}%"));
        }
        if (!string.IsNullOrWhiteSpace(query.EntityName)) q = q.Where(a => a.EntityName == query.EntityName);
        if (query.From is DateOnly from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            q = q.Where(a => a.Timestamp >= start);
        }
        if (query.To is DateOnly to && to < DateOnly.MaxValue)
        {
            var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            q = q.Where(a => a.Timestamp < end);
        }
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(a => a.Timestamp).ThenByDescending(a => a.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(a => new AuditLogDto(a.Id, a.Timestamp, a.User.FullName, a.Action, a.EntityName, a.EntityId, a.Details)).ToListAsync(ct);
        return new(items, total, query.Page, query.PageSize);
    }
}
