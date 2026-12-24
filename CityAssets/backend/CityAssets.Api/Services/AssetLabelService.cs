using CityAssets.Api.DTOs.Assets;
using CityAssets.Core.Enums;
using CityAssets.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CityAssets.Api.Services;

public interface IAssetLabelService
{
    Task<ServiceResult<byte[]>> BuildSheetAsync(IReadOnlyCollection<int> assetIds, CancellationToken ct = default);
}

/// <summary>QR tags (brief 6.2): a PDF sheet of labels, 12 per page, each with the asset code, its type and its QR code.</summary>
public class AssetLabelService : IAssetLabelService
{
    private const int Columns = 3;
    private const int RowsPerPage = 4;
    private const int LabelsPerPage = Columns * RowsPerPage;
    private const int MaxLabels = 120;

    private readonly AppDbContext _db;
    private readonly IQrCodeService _qr;

    static AssetLabelService()
    {
        // QuestPDF needs a license type. The Community license is free for students and small teams.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public AssetLabelService(AppDbContext db, IQrCodeService qr)
    {
        _db = db;
        _qr = qr;
    }

    public async Task<ServiceResult<byte[]>> BuildSheetAsync(IReadOnlyCollection<int> assetIds, CancellationToken ct = default)
    {
        var ids = assetIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return ServiceResult<byte[]>.Fail(ServiceError.Validation, "Choose at least one asset.");
        }

        if (ids.Count > MaxLabels)
        {
            return ServiceResult<byte[]>.Fail(ServiceError.Validation, $"You can print at most {MaxLabels} labels at once.");
        }

        // Removed assets are no longer in the field, so they get no label.
        var assets = await _db.Assets
            .AsNoTracking()
            .Where(a => ids.Contains(a.Id) && a.Status != AssetStatus.Removed)
            .OrderBy(a => a.Code)
            .Select(a => new { a.Code, TypeName = a.AssetType.Name })
            .ToListAsync(ct);

        if (assets.Count == 0)
        {
            return ServiceResult<byte[]>.Fail(ServiceError.NotFound, "None of the chosen assets can be printed.");
        }

        var labels = assets.Select(a => new LabelData(a.Code, a.TypeName, _qr.GeneratePng(a.Code))).ToList();

        var pdf = Document.Create(document =>
        {
            foreach (var pageLabels in labels.Chunk(LabelsPerPage))
            {
                document.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1, Unit.Centimetre);
                    page.Content().Column(column =>
                    {
                        for (var row = 0; row < RowsPerPage; row++)
                        {
                            var rowIndex = row;
                            column.Item().Height(6.5f, Unit.Centimetre).Row(cells =>
                            {
                                for (var col = 0; col < Columns; col++)
                                {
                                    var index = rowIndex * Columns + col;
                                    var label = index < pageLabels.Length ? pageLabels[index] : null;
                                    cells.RelativeItem().Element(cell => ComposeLabel(cell, label));
                                }
                            });
                        }
                    });
                });
            }
        }).GeneratePdf();

        return ServiceResult<byte[]>.Success(pdf);
    }

    private static void ComposeLabel(IContainer container, LabelData? label)
    {
        if (label is null)
        {
            return;
        }

        container
            .Padding(4)
            .Border(0.5f)
            .BorderColor(Colors.Grey.Medium)
            .Padding(8)
            .Column(column =>
            {
                column.Item().AlignCenter().Text(label.Code).FontSize(14).Bold();
                column.Item().AlignCenter().Text(label.TypeName).FontSize(9).FontColor(Colors.Grey.Darken2);
                column.Item().PaddingTop(6).AlignCenter().Width(3.6f, Unit.Centimetre).Image(label.Png);
            });
    }

    private sealed record LabelData(string Code, string TypeName, byte[] Png);
}