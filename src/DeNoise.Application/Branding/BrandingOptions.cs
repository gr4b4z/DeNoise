using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace DeNoise.Application.Branding;

/// <summary>
/// Deploy-time white-label settings (<c>Branding:*</c>, ADR-19): the product name shown in the UI and in e-mail, an
/// optional logo, and an optional accent colour per theme. Severity colours are never brandable (08 §0). One brand per
/// installation; nothing here is stored in the database.
/// </summary>
public sealed partial class BrandingOptions
{
    public const string Section = "Branding";
    public const string DefaultProductName = "DeNoise";
    public const int MaxProductNameLength = 40;

    /// <summary>Replaces "DeNoise" in the rail, the login page, the browser title, product mentions in UI copy and e-mail.</summary>
    public string ProductName { get; set; } = DefaultProductName;

    /// <summary>Logo shown instead of the product name in the rail and above the login form: an absolute <c>https</c> URL or a root-relative path.</summary>
    public string? LogoUrl { get; set; }

    /// <summary>Light-theme accent (<c>#RRGGBB</c>), replacing <c>--accent</c>: links, focus ring, primary buttons (white text).</summary>
    public string? AccentColor { get; set; }

    /// <summary>Dark-theme accent (<c>#RRGGBB</c>), primary buttons with <c>#12151A</c> text; falls back to the built-in dark accent when unset.</summary>
    public string? AccentColorDark { get; set; }

    /// <summary>The trimmed product name; what every consumer should display.</summary>
    public string Name => string.IsNullOrWhiteSpace(ProductName) ? DefaultProductName : ProductName.Trim();

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    public static partial Regex HexColor();
}

/// <summary>
/// Fails start-up on a branding value that would break the UI or a header: control characters in the name (e-mail
/// subject), a logo URL that is not https or root-relative, or an accent that does not reach WCAG AA contrast (4.5:1)
/// against the surfaces and the white button text the built-in accents are designed for (and meet).
/// </summary>
public sealed class BrandingOptionsValidator : IValidateOptions<BrandingOptions>
{
    /// <summary>
    /// Light theme: white primary-button text (<c>--on-accent</c>) and <c>--surface</c> behind links (both white). <c>--bg</c> is not
    /// checked: the built-in accent is the reference and reaches only 4.3:1 there.
    /// </summary>
    public static readonly string[] LightBackgrounds = ["#FFFFFF"];

    /// <summary>
    /// Dark theme: <c>--surface</c> and <c>--bg</c> behind links and focus rings; <c>--bg</c> is also the primary-button
    /// text (<c>--on-accent</c>), so an accepted accent, even <c>#FFFFFF</c>, keeps its button label readable.
    /// </summary>
    public static readonly string[] DarkBackgrounds = ["#1A1E25", "#12151A"];

    public const double MinContrast = 4.5;

    public ValidateOptionsResult Validate(string? name, BrandingOptions options)
    {
        var errors = new List<string>();
        var product = options.ProductName?.Trim() ?? string.Empty;
        if (product.Length == 0) errors.Add("Branding:ProductName must not be empty.");
        else if (product.Length > BrandingOptions.MaxProductNameLength) errors.Add($"Branding:ProductName must be at most {BrandingOptions.MaxProductNameLength} characters.");
        if (product.Any(char.IsControl)) errors.Add("Branding:ProductName must not contain control characters or line breaks.");

        if (!string.IsNullOrWhiteSpace(options.LogoUrl) && !IsAllowedLogoUrl(options.LogoUrl.Trim()))
        {
            errors.Add("Branding:LogoUrl must be an absolute https URL or a root-relative path (/...).");
        }

        CheckAccent(errors, "Branding:AccentColor", options.AccentColor, LightBackgrounds);
        CheckAccent(errors, "Branding:AccentColorDark", options.AccentColorDark, DarkBackgrounds);
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    public static bool IsAllowedLogoUrl(string url)
    {
        if (url.Any(c => char.IsControl(c) || char.IsWhiteSpace(c))) return false;
        if (url.StartsWith('/')) return !url.StartsWith("//", StringComparison.Ordinal) && !url.StartsWith("/\\", StringComparison.Ordinal);
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host);
    }

    private static void CheckAccent(List<string> errors, string key, string? value, string[] backgrounds)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var color = value.Trim();
        if (!BrandingOptions.HexColor().IsMatch(color))
        {
            errors.Add($"{key} must be a colour in the form #RRGGBB.");
            return;
        }
        foreach (var background in backgrounds)
        {
            var ratio = Contrast(color, background);
            if (ratio < MinContrast)
            {
                errors.Add(string.Create(CultureInfo.InvariantCulture, $"{key} {color} has contrast {ratio:0.00}:1 against {background}; at least {MinContrast}:1 is required. Pick a darker (light theme) or lighter (dark theme) shade."));
            }
        }
    }

    /// <summary>WCAG 2.x contrast ratio of two <c>#RRGGBB</c> colours.</summary>
    public static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string hex)
    {
        static double Channel(string hex, int offset)
        {
            var c = int.Parse(hex.AsSpan(offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }
        return (0.2126 * Channel(hex, 1)) + (0.7152 * Channel(hex, 3)) + (0.0722 * Channel(hex, 5));
    }
}
