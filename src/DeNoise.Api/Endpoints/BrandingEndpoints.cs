using System.Reflection;
using DeNoise.Application.Branding;
using DeNoise.Contracts;
using Microsoft.Extensions.Options;

namespace DeNoise.Api.Endpoints;

/// <summary>White-label settings and the running version for the UI (ADR-19).</summary>
public static class BrandingEndpoints
{
    public static IEndpointRouteBuilder MapBranding(this IEndpointRouteBuilder app)
    {
        app.MapGet("/auth/branding", (IOptions<BrandingOptions> options) => Results.Ok(ToResponse(options.Value)))
            .AllowAnonymous().WithTags("Branding").WithName("GetBranding")
            .WithDescription("Product name, logo and accent colours from `Branding:*`. Anonymous like `/auth/providers`, because the login page shows them; contains nothing that is not on the page.")
            .Produces<BrandingResponse>();

        app.MapGet("/api/v1/about", () => Results.Ok(new AboutResponse(AppVersion.Current)))
            .RequireAuthorization().WithTags("Branding").WithName("GetAbout")
            .WithDescription("The release tag the running image was built from (`v1.4.0`), or `dev` for a local build. Signed-in users only.")
            .Produces<AboutResponse>();

        return app;
    }

    public static BrandingResponse ToResponse(BrandingOptions b) => new(
        b.Name,
        string.IsNullOrWhiteSpace(b.LogoUrl) ? null : b.LogoUrl.Trim(),
        string.IsNullOrWhiteSpace(b.AccentColor) ? null : b.AccentColor.Trim().ToUpperInvariant(),
        string.IsNullOrWhiteSpace(b.AccentColorDark) ? null : b.AccentColorDark.Trim().ToUpperInvariant());
}

/// <summary>The informational version stamped at build time (Directory.Build.props, build/Dockerfile <c>VERSION</c>).</summary>
public static class AppVersion
{
    public static string Current { get; } = Read();

    private static string Read()
    {
        var value = typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(value)) return "dev";
        var plus = value.IndexOf('+', StringComparison.Ordinal);
        return plus > 0 ? value[..plus] : value;
    }
}
