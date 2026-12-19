using Microsoft.Extensions.Configuration;

namespace AltheaStore.Services;

public static class StoreSettings
{
    public const decimal FreeShippingThreshold = 45m;
    public const decimal ShippingFee = 5.95m;
    public const string DefaultFlashDropUrl = "https://flash-drop.com/expediteur/index.php";

    public static decimal ShippingFor(decimal subtotal) =>
        subtotal >= FreeShippingThreshold ? 0m : ShippingFee;

    /// <summary>
    /// Delivery portal opened after an order is confirmed. Configurable with Delivery:FlashDropUrl.
    /// </summary>
    public static string FlashDropUrl(IConfiguration config)
    {
        var configured = config["Delivery:FlashDropUrl"];
        if (!string.IsNullOrWhiteSpace(configured) &&
            Uri.TryCreate(configured.Trim(), UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
        {
            return uri.AbsoluteUri;
        }

        return DefaultFlashDropUrl;
    }
}
