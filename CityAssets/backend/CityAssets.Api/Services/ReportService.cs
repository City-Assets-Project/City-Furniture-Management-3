using System.Globalization;
using System.Text;
using CityAssets.Api.DTOs.Operations;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CityAssets.Api.Services;

public interface IReportService
{
    Task<ServiceResult<MaintenanceReportDto>> MaintenanceAsync(ReportQuery query, CancellationToken ct);
    Task<ServiceResult<byte[]>> WorkOrdersCsvAsync(ReportQuery query, CancellationToken ct);
    Task<ServiceResult<byte[]>> WorkOrdersPdfAsync(ReportQuery query, CancellationToken ct);
}

/// <summary>FR-26 to FR-28. Every number is about the work orders created in the chosen period.</summary>
public sealed class ReportService(AppDbContext db) : IReportService
{
    private sealed record Row(int Id, string Title, string Asset, string AssetType, string District, string? Technician,
        WorkOrderPriority Priority, WorkOrderStatus Status, DateTime CreatedAt, DateTime DueDate, DateTime? CompletedAt, decimal? Cost)
    {
        // Completed work that is waiting for verification is already repaired.
        public bool Finished => Status is WorkOrderStatus.Completed or WorkOrderStatus.Verified;
        public double? RepairDays => Finished && CompletedAt.HasValue ? (CompletedAt.Value - CreatedAt).TotalDays : null;
    }

    public async Task<ServiceResult<MaintenanceReportDto>> MaintenanceAsync(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Period(query);
        if (from > to) return ServiceResult<MaintenanceReportDto>.Fail(ServiceError.Validation, "The start date must not be after the end date.");
        var rows = await LoadAsync(from, to, ct);
        var now = DateTime.UtcNow;

        return ServiceResult<MaintenanceReportDto>.Success(new(from, to, rows.Count, rows.Count(r => r.Finished),
            rows.Count(r => r.DueDate < now && (r.Status is WorkOrderStatus.Open or WorkOrderStatus.Assigned or WorkOrderStatus.InProgress)),
            rows.Sum(r => r.Cost ?? 0), Average(rows),
            Enum.GetValues<WorkOrderStatus>().Select(s => new ReportCountDto(s.ToString(), rows.Count(r => r.Status == s))).ToList(),
            Enum.GetValues<WorkOrderPriority>().Select(p => new ReportCountDto(p.ToString(), rows.Count(r => r.Priority == p))).ToList(),
            Group(rows, r => r.District), Group(rows, r => r.AssetType),
            Group(rows.Where(r => r.Technician is not null), r => r.Technician!),
            Months(from, to).Select(m =>
            {
                var month = rows.Where(r => r.CreatedAt.Year == m.Year && r.CreatedAt.Month == m.Month).ToList();
                return new ReportMonthDto(m.Year, m.Month, month.Count, month.Sum(r => r.Cost ?? 0));
            }).ToList()));
    }

    public async Task<ServiceResult<byte[]>> WorkOrdersCsvAsync(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Period(query);
        if (from > to) return ServiceResult<byte[]>.Fail(ServiceError.Validation, "The start date must not be after the end date.");
        var csv = new StringBuilder("Order,Title,Asset,Asset type,District,Technician,Priority,Status,Created,Due,Completed,Cost (JOD)\r\n");
        foreach (var r in await LoadAsync(from, to, ct))
        {
            csv.AppendJoin(',', r.Id.ToString(CultureInfo.InvariantCulture), Cell(r.Title), Cell(r.Asset), Cell(r.AssetType), Cell(r.District),
                Cell(r.Technician), r.Priority, r.Status, Day(r.CreatedAt), Day(r.DueDate), Day(r.CompletedAt),
                r.Cost?.ToString("0.00", CultureInfo.InvariantCulture)).Append("\r\n");
        }
        // The byte order mark makes Excel read Arabic text correctly.
        return ServiceResult<byte[]>.Success(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray());
    }

    public async Task<ServiceResult<byte[]>> WorkOrdersPdfAsync(ReportQuery query, CancellationToken ct)
    {
        var (from, to) = Period(query);
        if (from > to) return ServiceResult<byte[]>.Fail(ServiceError.Validation, "The start date must not be after the end date.");
        var rows = await LoadAsync(from, to, ct);
        var columns = new[] { "Work order", "Asset code", "Type", "District", "Technician", "Created", "Completed", "Cost (JOD)" };
        var pdf = Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(28);
            page.DefaultTextStyle(style => style.FontSize(9));
            page.Header().PaddingBottom(14).Column(column =>
            {
                column.Item().Text("CityAssets maintenance report").FontSize(20).Bold();
                column.Item().Text($"{from:dd MMM yyyy} to {to:dd MMM yyyy} (created date) · {rows.Count} work orders");
            });
            page.Content().Table(table =>
            {
                table.ColumnsDefinition(definition =>
                {
                    definition.RelativeColumn(3);
                    foreach (var _ in columns.Skip(1)) definition.RelativeColumn();
                });
                table.Header(header =>
                {
                    foreach (var name in columns)
                        header.Cell().Background(Colors.Grey.Lighten3).Padding(5).Text(name).Bold();
                });
                foreach (var row in rows)
                {
                    foreach (var value in new[]
                    {
                        $"#{row.Id} {row.Title}", row.Asset, row.AssetType, row.District, row.Technician,
                        Day(row.CreatedAt), Day(row.CompletedAt), row.Cost?.ToString("0.00", CultureInfo.InvariantCulture),
                    })
                        table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(5).Text(value ?? "—");
                }
                if (rows.Count == 0) table.Cell().ColumnSpan((uint)columns.Length).Padding(8).Text("No work orders in this period.");
            });
            page.Footer().AlignRight().Text(text =>
            {
                text.Span("Page ");
                text.CurrentPageNumber();
            });
        })).GeneratePdf();
        return ServiceResult<byte[]>.Success(pdf);
    }

    private Task<List<Row>> LoadAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        return db.WorkOrders.AsNoTracking().Where(w => w.CreatedAt >= start && w.CreatedAt < end).OrderBy(w => w.Id)
            .Select(w => new Row(w.Id, w.Title, w.Asset.Code, w.Asset.AssetType.Name, w.Asset.District.Name,
                w.AssignedTo == null ? null : w.AssignedTo.FullName, w.Priority, w.Status, w.CreatedAt, w.DueDate, w.CompletedAt, w.ActualCost))
            .ToListAsync(ct);
    }

    private static readonly DateOnly Oldest = new(2000, 1, 1);

    private static (DateOnly From, DateOnly To) Period(ReportQuery query)
    {
        // Bounded, so a far away date cannot overflow or build an endless list of months.
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var to = query.To is DateOnly t && t < today ? t : today;
        if (to < Oldest) to = Oldest;
        var from = query.From ?? to.AddMonths(-6);
        return (from < Oldest ? Oldest : from, to);
    }

    private static IEnumerable<DateOnly> Months(DateOnly from, DateOnly to)
    {
        for (var m = new DateOnly(from.Year, from.Month, 1); m <= to; m = m.AddMonths(1)) yield return m;
    }

    private static List<ReportGroupDto> Group(IEnumerable<Row> rows, Func<Row, string> key) => rows.GroupBy(key)
        .Select(g => new ReportGroupDto(g.Key, g.Count(), g.Count(r => r.Finished), g.Sum(r => r.Cost ?? 0), Average(g)))
        .OrderByDescending(g => g.Orders).ThenBy(g => g.Name).ToList();

    private static double? Average(IEnumerable<Row> rows)
    {
        var average = rows.Average(r => r.RepairDays);
        return average.HasValue ? Math.Round(average.Value, 1) : null;
    }

    private static string? Day(DateTime? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Quotes a text cell. A leading = + - @ would run as a formula in Excel, so it gets an apostrophe.</summary>
    private static string Cell(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if ("=+-@\t\r".Contains(text[0])) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }
}
