using System.Text.Json;
using AltheaStore.Models;

namespace AltheaStore.Services;

/// <summary>
/// Thread-safe JSON file store for the single storefront video and its text block.
/// </summary>
public sealed class SiteSettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly object _gate = new();
    private readonly string _filePath;

    public SiteSettingsService(IWebHostEnvironment env)
    {
        _filePath = Path.Combine(env.ContentRootPath, "App_Data", "site-settings.json");
    }

    public string FilePath => _filePath;

    public SiteSettings Get()
    {
        lock (_gate)
        {
            try
            {
                if (!File.Exists(_filePath)) return new SiteSettings();

                var json = File.ReadAllText(_filePath);
                var settings = JsonSerializer.Deserialize<SiteSettings>(json, JsonOptions) ?? new SiteSettings();

                settings.VideoUrl = settings.VideoUrl?.Trim() ?? "";
                settings.VideoTitle = string.IsNullOrWhiteSpace(settings.VideoTitle)
                    ? SiteSettings.DefaultVideoTitle
                    : settings.VideoTitle.Trim();
                settings.VideoText = settings.VideoText?.Trim() ?? "";
                return settings;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                return new SiteSettings();
            }
        }
    }

    public void Save(SiteSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        lock (_gate)
        {
            var directory = Path.GetDirectoryName(_filePath)!;
            Directory.CreateDirectory(directory);

            var tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }
    }
}
