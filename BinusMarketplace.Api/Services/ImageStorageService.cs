namespace BinusMarketplace.Api.Services;

/// <summary>
/// Saves uploaded images to wwwroot/uploads and validates type/size.
/// Returns the stored relative path (e.g. "uploads/abc.jpg") which is turned
/// into an absolute URL by the controllers.
/// </summary>
public class ImageStorageService
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png" };
    private static readonly string[] AllowedContentTypes = { "image/jpeg", "image/png" };

    private readonly IWebHostEnvironment _env;

    public ImageStorageService(IWebHostEnvironment env) => _env = env;

    public bool IsAllowed(IFormFile file, out string error)
    {
        error = string.Empty;
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
        {
            error = "Hanya file .jpg, .jpeg, atau .png yang diperbolehkan.";
            return false;
        }
        if (!AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
        {
            error = "Tipe konten gambar tidak valid.";
            return false;
        }
        return true;
    }

    public bool IsWithinSize(IFormFile file, long maxBytes, out string error)
    {
        error = string.Empty;
        if (file.Length <= 0)
        {
            error = "File kosong.";
            return false;
        }
        if (file.Length > maxBytes)
        {
            error = $"Ukuran file melebihi batas {maxBytes / (1024 * 1024)}MB.";
            return false;
        }
        return true;
    }

    /// <summary>Persists the file and returns a relative path like "uploads/{guid}.jpg".</summary>
    public async Task<string> SaveAsync(IFormFile file, CancellationToken ct = default)
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var uploadsDir = Path.Combine(webRoot, "uploads");
        Directory.CreateDirectory(uploadsDir);

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream, ct);

        return $"uploads/{fileName}";
    }
}
