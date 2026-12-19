using AltheaStore.Models;
using AltheaStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AltheaStore.Controllers;

[Authorize(Roles = "Admin")]
[Route("admin/settings")]
public class AdminSettingsController : Controller
{
    private const long MaxUploadBodyBytes = 100L * 1024 * 1024;

    private readonly SiteSettingsService _settings;
    private readonly UploadStorage _storage;

    public AdminSettingsController(SiteSettingsService settings, UploadStorage storage)
    {
        _settings = settings;
        _storage = storage;
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Store video";
        ViewData["Active"] = "settings";

        var settings = _settings.Get();
        var fileName = string.IsNullOrWhiteSpace(settings.VideoUrl)
            ? null
            : Path.GetFileName(settings.VideoUrl.Split('?', '#')[0]);

        return View("~/Views/Admin/Settings.cshtml", new AdminSettingsViewModel
        {
            Settings = settings,
            VideoFileName = fileName
        });
    }

    [HttpPost("video")]
    [ValidateAntiForgeryToken]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBodyBytes)]
    [RequestSizeLimit(MaxUploadBodyBytes)]
    public async Task<IActionResult> UploadVideo(IFormFile? video)
    {
        if (video is null || video.Length == 0)
        {
            TempData["Error"] = "Choose a video file to upload.";
            return RedirectToAction(nameof(Index));
        }

        var upload = await _storage.SaveVideoAsync(video);
        if (!upload.Ok || upload.Url is null)
        {
            TempData["Error"] = upload.Error ?? "The video could not be uploaded.";
            return RedirectToAction(nameof(Index));
        }

        var settings = _settings.Get();
        var previousUrl = settings.VideoUrl;
        settings.VideoUrl = upload.Url;
        settings.UpdatedAtUtc = DateTime.UtcNow;

        try
        {
            _settings.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _storage.Delete(upload.Url);
            TempData["Error"] = "The video could not be saved. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        if (!string.Equals(previousUrl, upload.Url, StringComparison.OrdinalIgnoreCase))
            _storage.Delete(previousUrl);

        TempData["Toast"] = "Storefront video uploaded and published.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("video/remove")]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveVideo()
    {
        var settings = _settings.Get();
        if (string.IsNullOrWhiteSpace(settings.VideoUrl))
        {
            TempData["Toast"] = "No video is currently published.";
            return RedirectToAction(nameof(Index));
        }

        var previousUrl = settings.VideoUrl;
        settings.VideoUrl = "";
        settings.UpdatedAtUtc = DateTime.UtcNow;

        try
        {
            _settings.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TempData["Error"] = "The video could not be removed. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        _storage.Delete(previousUrl);
        TempData["Toast"] = "Video removed from the storefront.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("details")]
    [ValidateAntiForgeryToken]
    public IActionResult SaveDetails(string? videoTitle, string? videoText)
    {
        var title = (videoTitle ?? "").Trim();
        var text = (videoText ?? "").Trim();

        if (title.Length == 0)
        {
            TempData["Error"] = "Enter a heading for the video block.";
            return RedirectToAction(nameof(Index));
        }

        if (title.Length > 80)
        {
            TempData["Error"] = "The heading must be 80 characters or fewer.";
            return RedirectToAction(nameof(Index));
        }

        if (text.Length > 400)
        {
            TempData["Error"] = "The description must be 400 characters or fewer.";
            return RedirectToAction(nameof(Index));
        }

        var settings = _settings.Get();
        settings.VideoTitle = title;
        settings.VideoText = text;
        settings.UpdatedAtUtc = DateTime.UtcNow;

        try
        {
            _settings.Save(settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TempData["Error"] = "The text could not be saved. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Toast"] = "Video block text saved.";
        return RedirectToAction(nameof(Index));
    }
}
