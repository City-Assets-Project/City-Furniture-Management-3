using QRCoder;

namespace CityAssets.Api.Services;

public interface IQrCodeService
{
    /// <summary>The link inside the QR code, for example http://localhost:4200/assets/scan/BEN-000123.</summary>
    string BuildLink(string assetCode);

    /// <summary>A PNG image of the QR code for this asset.</summary>
    byte[] GeneratePng(string assetCode);
}

/// <summary>QR tags (brief 6.2): each asset gets a QR code that encodes a link to its scan page.</summary>
public class QrCodeService : IQrCodeService
{
    private readonly string _frontendUrl;

    public QrCodeService(IConfiguration configuration)
    {
        // Set "App:FrontendUrl" in user-secrets or appsettings for the real address of the Angular app.
        _frontendUrl = (configuration["App:FrontendUrl"] ?? "http://localhost:4200").TrimEnd('/');
    }

    public string BuildLink(string assetCode) => $"{_frontendUrl}/assets/scan/{assetCode}";

    public byte[] GeneratePng(string assetCode)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(BuildLink(assetCode), QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data);
        return png.GetGraphic(20);
    }
}
