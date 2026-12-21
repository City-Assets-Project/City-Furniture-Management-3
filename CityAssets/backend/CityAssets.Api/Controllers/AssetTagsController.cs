using CityAssets.Api.DTOs.Assets;
using CityAssets.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>QR tags (brief 6.2). Every logged-in user can read them.</summary>
[Route("api/assets")]
[Authorize]
public class AssetTagsController : ApiControllerBase
{
    private readonly IAssetService _assets;
    private readonly IAssetScanService _scan;
    private readonly IQrCodeService _qr;

    public AssetTagsController(IAssetService assets, IAssetScanService scan, IQrCodeService qr)
    {
        _assets = assets;
        _scan = scan;
        _qr = qr;
    }

    /// <summary>The QR code of an asset as a PNG image. It encodes the link to the scan page of the asset.</summary>
    /// <response code="404">No asset with this id.</response>
    [HttpGet("{id:int}/qr")]
    [Produces("image/png")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQr(int id, CancellationToken ct)
    {
        var asset = await _assets.GetByIdAsync(id, ct);
        if (asset is null)
        {
            return NotFound();
        }

        return File(_qr.GeneratePng(asset.Code), "image/png");
    }

    /// <summary>Finds an asset from the code read in a scanned QR link, for example BEN-000123.</summary>
    /// <response code="404">The code does not exist, or the asset was removed. The message says which.</response>
    [HttpGet("scan/{code}")]
    [ProducesResponseType(typeof(AssetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AssetDto>> Scan(string code, CancellationToken ct)
    {
        var result = await _scan.FindByCodeAsync(code, ct);
        return result.IsSuccess ? Ok(result.Value) : ServiceProblem(result);
    }
}