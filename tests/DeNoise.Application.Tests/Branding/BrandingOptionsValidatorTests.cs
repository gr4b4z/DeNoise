using DeNoise.Application.Branding;

namespace DeNoise.Application.Tests.Branding;

/// <summary>ADR-19: branding values that would break a header, the page or WCAG AA contrast fail start-up.</summary>
[Trait("Category", "Unit")]
public sealed class BrandingOptionsValidatorTests
{
    private static readonly BrandingOptionsValidator Validator = new();

    private static IEnumerable<string> Errors(BrandingOptions options)
    {
        var result = Validator.Validate(null, options);
        return result.Succeeded ? [] : result.Failures ?? [];
    }

    [Fact]
    public void Defaults_are_valid_and_name_the_product_DeNoise()
    {
        var options = new BrandingOptions();
        Errors(options).Should().BeEmpty();
        options.Name.Should().Be("DeNoise");
    }

    [Fact]
    public void A_full_brand_is_valid_and_the_name_is_trimmed()
    {
        var options = new BrandingOptions { ProductName = "  Acme Ops  ", LogoUrl = "https://cdn.acme.example/logo.svg", AccentColor = "#0B5CAD", AccentColorDark = "#7DB4FF" };
        Errors(options).Should().BeEmpty();
        options.Name.Should().Be("Acme Ops");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Acme\r\nBcc: someone@example.test")]
    [InlineData("Tab\tname")]
    [InlineData("A name that is much too long to fit the rail ok")]
    public void Product_names_that_are_empty_contain_control_characters_or_are_too_long_are_rejected(string name)
        => Errors(new BrandingOptions { ProductName = name }).Should().ContainSingle(e => e.StartsWith("Branding:ProductName", StringComparison.Ordinal));

    [Theory]
    [InlineData("https://cdn.acme.example/logo.svg", true)]
    [InlineData("/branding/logo.png", true)]
    [InlineData("http://cdn.acme.example/logo.svg", false)]
    [InlineData("//cdn.acme.example/logo.svg", false)]
    [InlineData("/\\cdn.acme.example/logo.svg", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("data:image/svg+xml;base64,PHN2Zz4=", false)]
    [InlineData("logo.svg", false)]
    [InlineData("https://cdn.acme.example/logo name.svg", false)]
    public void Logo_urls_must_be_https_or_root_relative(string url, bool allowed)
        => Errors(new BrandingOptions { LogoUrl = url }).Should().HaveCount(allowed ? 0 : 1);

    [Theory]
    [InlineData("#2F6FEB", true)]  // the built-in light accent
    [InlineData("#0B5CAD", true)]
    [InlineData("#6EA0FF", false)] // the dark accent is too light for white button text
    [InlineData("#FFCC00", false)]
    [InlineData("2F6FEB", false)]
    [InlineData("#2F6", false)]
    [InlineData("red", false)]
    public void Light_accent_needs_a_hex_colour_with_AA_contrast_against_white_and_the_page(string color, bool allowed)
    {
        var errors = Errors(new BrandingOptions { AccentColor = color }).ToList();
        if (allowed) errors.Should().BeEmpty();
        else errors.Should().NotBeEmpty().And.OnlyContain(e => e.StartsWith("Branding:AccentColor ", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("#6EA0FF", true)]  // the built-in dark accent
    [InlineData("#FFFFFF", true)]  // readable: dark-theme buttons use #12151A text (--on-accent)
    [InlineData("#2F6FEB", false)] // too dark on the dark surfaces
    [InlineData("#zzzzzz", false)]
    public void Dark_accent_needs_AA_contrast_against_the_dark_surfaces(string color, bool allowed)
    {
        var errors = Errors(new BrandingOptions { AccentColorDark = color }).ToList();
        if (allowed) errors.Should().BeEmpty();
        else errors.Should().NotBeEmpty().And.OnlyContain(e => e.StartsWith("Branding:AccentColorDark", StringComparison.Ordinal));
    }

    [Fact]
    public void The_contrast_error_names_the_measured_ratio_and_the_background()
        => Errors(new BrandingOptions { AccentColor = "#FFCC00" }).First().Should().Contain("#FFFFFF").And.Contain(":1").And.Contain("4.5");

    [Fact]
    public void Contrast_matches_the_WCAG_formula()
    {
        BrandingOptionsValidator.Contrast("#000000", "#FFFFFF").Should().BeApproximately(21, 0.01);
        BrandingOptionsValidator.Contrast("#FFFFFF", "#FFFFFF").Should().BeApproximately(1, 0.001);
        BrandingOptionsValidator.Contrast("#2F6FEB", "#FFFFFF").Should().BeGreaterThan(4.5);
    }
}
