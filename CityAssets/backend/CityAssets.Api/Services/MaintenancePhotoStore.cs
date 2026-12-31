namespace CityAssets.Api.Services;

/// <summary>Validates and stores JPEG/PNG photos for maintenance and citizen reports.</summary>
public sealed class MaintenancePhotoStore(IWebHostEnvironment environment)
{
    private const string Prefix = "/uploads/maintenance/";
    private const string CitizenPrefix = "/uploads/citizen-reports/";
    public const long MaxBytes = 5 * 1024 * 1024;
    private string Folder(string prefix) => Path.Combine(environment.WebRootPath ??
        Path.Combine(environment.ContentRootPath, "wwwroot"), "uploads", prefix.TrimEnd('/').Split('/')[^1]);

    public bool Exists(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        if (!url.StartsWith(Prefix, StringComparison.Ordinal)) return false;
        string name = url[Prefix.Length..];
        string ext = Path.GetExtension(name);
        return name == Path.GetFileName(name) && !name.Contains('\\') && (ext is ".jpg" or ".png") && Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _)
            && File.Exists(Path.Combine(Folder(Prefix), name));
    }

    public Task<ServiceResult<string>> SaveAsync(IFormFile? file, CancellationToken ct) => SaveAsync(file, Prefix, ct);
    public Task<ServiceResult<string>> SaveCitizenReportAsync(IFormFile? file, CancellationToken ct) => SaveAsync(file, CitizenPrefix, ct);
    public void DiscardCitizenReportPhoto(string url) => File.Delete(Path.Combine(Folder(CitizenPrefix), Path.GetFileName(url)));

    private async Task<ServiceResult<string>> SaveAsync(IFormFile? file, string prefix, CancellationToken ct)
    {
        if (file is null || file.Length < 8 || file.Length > MaxBytes)
            return ServiceResult<string>.Fail(ServiceError.Validation, "Choose a JPEG or PNG up to 5 MB.");
        await using var input = file.OpenReadStream();
        var header = new byte[8];
        await input.ReadExactlyAsync(header, ct);
        bool png = header.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        bool jpeg = header[0] == 255 && header[1] == 216 && header[2] == 255;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!(png && ext == ".png") && !(jpeg && (ext is ".jpg" or ".jpeg")))
            return ServiceResult<string>.Fail(ServiceError.Validation, "Invalid image type or signature.");
        var folder = Folder(prefix);
        Directory.CreateDirectory(folder);
        var name = Guid.NewGuid().ToString("N") + (png ? ".png" : ".jpg");
        var path = Path.Combine(folder, name);
        try
        {
            await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await output.WriteAsync(header.AsMemory(), ct);
            await input.CopyToAsync(output, ct);
        }
        catch { File.Delete(path); throw; }
        return ServiceResult<string>.Success(prefix + name);
    }
}
