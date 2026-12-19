namespace AltheaStore.Models;

/// <summary>Editable store-wide settings persisted in App_Data/site-settings.json.</summary>
public class SiteSettings
{
    public const string DefaultVideoTitle = "How to Use Our Products";
    public const string DefaultVideoText =
        "Watch how to apply the Lash & Brow Serum along the lash line and over the brows for fuller, healthier-looking lashes and brows.";

    public string VideoUrl { get; set; } = "";
    public string VideoTitle { get; set; } = DefaultVideoTitle;
    public string VideoText { get; set; } = DefaultVideoText;
    public DateTime? UpdatedAtUtc { get; set; }
}
