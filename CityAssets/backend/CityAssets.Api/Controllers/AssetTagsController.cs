using CityAssets.Api.DTOs.Assets;
using CityAssets.Api.Services;
using CityAssets.Core.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CityAssets.Api.Controllers;

/// <summary>QR tags (brief 6.2). Every logged-in user can read the image and scan a code; only the Admin prints label sheets.</summary>
[Route("api/assets")]
[Authorize]
public class AssetTagsController : ApiControllerBase
{
    private readonly IAssetService _assets;
    private readonly IAssetScanService _scan;
    private readonly IAssetLabelService _labels;
    private readonly IQrCodeService _qr;

    public AssetTagsController(IAssetService assets, IAssetScanService scan, IAssetLabelService labels, IQrCodeService qr)
    {
        _assets = assets;
        _scan = scan;
        _labels = labels;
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

    /// <summary>A PDF sheet of QR labels for the chosen assets, 12 per page (Admin). Removed assets get no label.</summary>
    /// <param name="ids">Asset ids, for example ids=1&amp;ids=2&amp;ids=3. At most 120.</param>
    /// <response code="400">No asset chosen, or too many.</response>
    /// <response code="403">Not an Admin.</response>
    /// <response code="404">None of the chosen assets can be printed.</response>
    [HttpGet("labels")]
    [Authorize(Roles = RoleNames.Admin)]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Labels([FromQuery] int[] ids, CancellationToken ct)
    {
        var result = await _labels.BuildSheetAsync(ids, ct);
        return result.IsSuccess
            ? File(result.Value!, "application/pdf", "asset-labels.pdf")
            : ServiceProblem(result);
    }
}