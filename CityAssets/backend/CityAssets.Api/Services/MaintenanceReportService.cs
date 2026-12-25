using CityAssets.Infrastructure.Data;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
namespace CityAssets.Api.Services;

public class MaintenanceReportService(
    AppDbContext dbContext)
{
    private sealed record ReportRow(int Id, string Title, string Code, string Type,
        string District, string Technician, DateTime CreatedAt, DateTime? CompletedAt, decimal? ActualCost);

    private async Task<List<ReportRow>> GetRowsAsync(DateTime from, DateTime to)
    {
        if (from >= to) throw new ArgumentException("Invalid date range.");
        return await dbContext.WorkOrders.AsNoTracking()
            .Where(w => w.CreatedAt >= from && w.CreatedAt < to)
            .OrderBy(w => w.CreatedAt).ThenBy(w => w.Id)
            .Select(w => new ReportRow(w.Id, w.Title, w.Asset.Code, w.Asset.AssetType.Name,
                w.Asset.District.Name, w.AssignedTo == null ? "-" : w.AssignedTo.FullName,
                w.CreatedAt, w.CompletedAt, w.ActualCost))
            .ToListAsync();
    }

    public async Task<byte[]> ExportExcelAsync(DateTime from, DateTime to)
    {
        var orders = await GetRowsAsync(from, to);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Maintenance");
        string[] headers = { "ID", "Work Order", "Asset", "Type", "District", "Technician", "Created (UTC)", "Completed (UTC)", "Cost" };
        for (int i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        sheet.Row(1).Style.Font.Bold = true;
        int row = 2;
        foreach (var order in orders)
        {
            sheet.Cell(row, 1).Value = order.Id;
            sheet.Cell(row, 2).Value = order.Title;
            sheet.Cell(row, 3).Value = order.Code;
            sheet.Cell(row, 4).Value = order.Type;
            sheet.Cell(row, 5).Value = order.District;
            sheet.Cell(row, 6).Value = order.Technician;
            sheet.Cell(row, 7).Value = order.CreatedAt;
            if (order.CompletedAt.HasValue) sheet.Cell(row, 8).Value = order.CompletedAt.Value;
            if (order.ActualCost.HasValue) sheet.Cell(row, 9).Value = (double)order.ActualCost.Value;
            row++;
        }
        sheet.Columns(7, 8).Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
        sheet.Column(9).Style.NumberFormat.Format = "0.00";
        sheet.SheetView.FreezeRows(1);
        // Explicit widths avoid depending on system fonts for auto-sizing on Linux.
        for (int i = 1; i <= 9; i++) sheet.Column(i).Width = i == 2 ? 45 : 21;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> ExportAsync(DateTime from, DateTime to)
    {
        var orders = await GetRowsAsync(from, to);
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(25);
                page.DefaultTextStyle(t => t.FontSize(9));

                page.Header().Column(column =>
                {
                    column.Item()
                        .Text("Maintenance Report")
                        .FontSize(20)
                        .Bold();

                    column.Item().Text(
                        $"{from:yyyy-MM-dd} to {to:yyyy-MM-dd}");
                });

                page.Content().PaddingTop(15).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2);
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                        columns.RelativeColumn();
                    });

                    string[] headers =
                    {
                        "Work Order", "Asset",
                        "Type", "District", "Technician",
                        "Created", "Completed", "Cost"
                    };

                    table.Header(header =>
                    {
                        foreach (var title in headers)
                        {
                            header.Cell()
                                .Background(Colors.Grey.Lighten2)
                                .Padding(5)
                                .Text(title)
                                .Bold();
                        }
                    });

                    foreach (var order in orders)
                    {
                        string[] values =
                        {
                            $"#{order.Id} {order.Title}",
                            order.Code,
                            order.Type,
                            order.District,
                            order.Technician,
                            order.CreatedAt.ToString("yyyy-MM-dd"),
                            order.CompletedAt?.ToString(
                                "yyyy-MM-dd") ?? "-",
                            order.ActualCost?.ToString("F2") ?? "-"
                        };

                        foreach (var value in values)
                        {
                            table.Cell()
                                .BorderBottom(1)
                                .BorderColor(Colors.Grey.Lighten2)
                                .Padding(5)
                                .Text(value);
                        }
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                });
            });
        }).GeneratePdf();
    }
}