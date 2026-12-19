namespace AltheaStore.Services;

public sealed record UploadResult(bool Ok, string? Error, string? Url = null)
{
    public static UploadResult Fail(string error) => new(false, error);
    public static UploadResult Success(string url) => new(true, null, url);
}

/// <summary>
/// Stores admin-uploaded product images and the single storefront video.
/// Files are validated by size and magic bytes before they are written to disk.
/// </summary>
public sealed class UploadStorage
{
    public const long MaxImageBytes = 5 * 1024 * 1024;
    public const long MaxVideoBytes = 80 * 1024 * 1024;

    public string UploadsRoot { get; }
    public string ProductsDirectory { get; }
    public string VideoDirectory { get; }

    public UploadStorage(IWebHostEnvironment env, IConfiguration config)
    {
        var webRoot = string.IsNullOrWhiteSpace(env.WebRootPath)
            ? Path.Combine(env.ContentRootPath, "wwwroot")
            : env.WebRootPath;

        var configured = config["Storage:UploadsPath"];
        UploadsRoot = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(webRoot, "uploads")
            : Path.GetFullPath(configured.Trim(), env.ContentRootPath);

        ProductsDirectory = Path.Combine(UploadsRoot, "products");
        VideoDirectory = Path.Combine(UploadsRoot, "video");

        Directory.CreateDirectory(ProductsDirectory);
        Directory.CreateDirectory(VideoDirectory);
    }

    public async Task<UploadResult> SaveImageAsync(IFormFile? file, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return UploadResult.Fail("Choose an image file to upload.");

        if (file.Length > MaxImageBytes)
            return UploadResult.Fail($"Image is too large. Maximum size is {MaxImageBytes / (1024 * 1024)} MB.");

        var header = new byte[16];
        await using (var stream = file.OpenReadStream())
        {
            await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        }

        var extension = DetectImageExtension(header);
        if (extension is null)
            return UploadResult.Fail("Unsupported image. Upload a JPG, PNG, WebP or GIF file.");

        return await SaveAsync(file, ProductsDirectory, extension, "/uploads/products/", "image", ct);
    }

    public async Task<UploadResult> SaveVideoAsync(IFormFile? file, CancellationToken ct = default)
    {
        if (file is null || file.Length == 0)
            return UploadResult.Fail("Choose a video file to upload.");

        if (file.Length > MaxVideoBytes)
            return UploadResult.Fail($"Video is too large. Maximum size is {MaxVideoBytes / (1024 * 1024)} MB.");

        var header = new byte[64];
        await using (var stream = file.OpenReadStream())
        {
            await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        }

        var extension = DetectVideoExtension(header);
        if (extension is null)
            return UploadResult.Fail("Unsupported video. Upload an MP4, WebM or OGV file.");

        return await SaveAsync(file, VideoDirectory, extension, "/uploads/video/", "video", ct);
    }

    /// <summary>Returns true when the URL points at a file managed by <see cref="UploadStorage"/>.</summary>
    public static bool IsUploadUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url) && url.Trim().StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase);

    /// <summary>Deletes a managed upload. Paths outside the uploads directory are ignored.</summary>
    public void Delete(string? url)
    {
        if (!IsUploadUrl(url)) return;
        var value = url!.Trim();
        var relative = value["/uploads/".Length..];

        var cut = relative.IndexOfAny(new[] { '?', '#' });
        if (cut >= 0) relative = relative[..cut];

        if (relative.Length == 0 || relative.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
            return;

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(Path.Combine(UploadsRoot, relative));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return;
        }

        var rootWithSeparator = Path.TrimEndingDirectorySeparator(Path.GetFullPath(UploadsRoot)) + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase)) return;

        TryDeleteFile(fullPath);
    }

    public static string? DetectImageExtension(ReadOnlySpan<byte> header)
    {
        if (header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            return ".jpg";

        if (header.Length >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
            header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            return ".png";

        if (header.Length >= 6 && header[0] == (byte)'G' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
            header[3] == (byte)'8' && (header[4] == (byte)'7' || header[4] == (byte)'9') && header[5] == (byte)'a')
            return ".gif";

        if (header.Length >= 12 && header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' &&
            header[3] == (byte)'F' && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' &&
            header[11] == (byte)'P')
            return ".webp";

        return null;
    }

    public static string? DetectVideoExtension(ReadOnlySpan<byte> header)
    {
        // MP4 / ISO Base Media file: a "ftyp" box follows the 4-byte box size.
        if (header.Length >= 8 && header[4] == (byte)'f' && header[5] == (byte)'t' && header[6] == (byte)'y' &&
            header[7] == (byte)'p')
            return ".mp4";

        // WebM / Matroska share the EBML header.
        if (header.Length >= 4 && header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3)
            return ".webm";

        // Ogg container (Theora video).
        if (header.Length >= 4 && header[0] == (byte)'O' && header[1] == (byte)'g' && header[2] == (byte)'g' &&
            header[3] == (byte)'S')
            return ".ogv";

        return null;
    }

    private static async Task<UploadResult> SaveAsync(
        IFormFile file,
        string directory,
        string extension,
        string urlPrefix,
        string label,
        CancellationToken ct)
    {
        Directory.CreateDirectory(directory);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var destination = Path.Combine(directory, fileName);

        try
        {
            await using var target = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            await using var source = file.OpenReadStream();
            await source.CopyToAsync(target, ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDeleteFile(destination);
            return UploadResult.Fail($"The {label} could not be saved. Please try again.");
        }
        catch
        {
            TryDeleteFile(destination);
            throw;
        }

        return UploadResult.Success(urlPrefix + fileName);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best-effort cleanup only.
        }
    }
}
