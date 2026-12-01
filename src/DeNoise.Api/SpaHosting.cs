using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using DeNoise.Application.Branding;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;

namespace DeNoise.Api;

/// <summary>
/// Serves the React SPA that <c>build/Dockerfile</c> copies into <c>wwwroot</c> of the Api image, from the same origin as
/// the API (session cookie, CSRF and SSE assume it). Client-side routes fall back to <c>index.html</c>; paths under
/// <c>/api</c>, <c>/auth</c>, <c>/healthz</c> and <c>/openapi</c> never do, so an unknown API path stays a 404 and a
/// wrong method stays a 405. Without a built SPA (<c>dotnet run</c>, tests) nothing is registered and the Vite dev
/// server serves the UI. <c>index.html</c> is served branded (ADR-19): its <c>&lt;title&gt;</c> is the product name, the
/// accent colours are inlined and the brand is embedded as JSON, so the first paint never shows the built-in brand.
/// </summary>
public static class SpaHosting
{
    public const string RouteConstraintName = "spa";

    private static readonly StaticFileOptions FileOptions = new()
    {
        // Vite fingerprints everything under /assets.
        OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl =
            ctx.Context.Request.Path.StartsWithSegments("/assets", StringComparison.OrdinalIgnoreCase) ? "public, max-age=31536000, immutable" : "no-cache",
    };

    public static IServiceCollection AddSpaHosting(this IServiceCollection services)
    {
        services.AddSingleton<SpaIndexDocument>();
        return services.Configure<RouteOptions>(o => o.SetParameterPolicy<SpaPathConstraint>(RouteConstraintName));
    }

    /// <summary>Serves the branded <c>index.html</c> for <c>/</c> and <c>/index.html</c>, then static files, when <c>wwwroot/index.html</c> exists.</summary>
    /// <returns>Whether the SPA is present; pass it to <see cref="MapSpaFallback"/>.</returns>
    public static bool UseSpaStaticFiles(this WebApplication app)
    {
        if (!app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists) return false;
        var index = app.Services.GetRequiredService<SpaIndexDocument>();
        app.Use((ctx, next) =>
        {
            var path = ctx.Request.Path;
            var isIndex = path == "/" || path.Equals("/index.html", StringComparison.OrdinalIgnoreCase);
            return isIndex && (HttpMethods.IsGet(ctx.Request.Method) || HttpMethods.IsHead(ctx.Request.Method)) ? index.WriteAsync(ctx) : next(ctx);
        });
        app.UseStaticFiles(FileOptions);
        return true;
    }

    /// <summary>Maps the lowest-priority fallback: any non-file path outside the reserved prefixes returns the branded <c>index.html</c>.</summary>
    public static void MapSpaFallback(this WebApplication app) =>
        app.MapFallback($"{{*path:nonfile:{RouteConstraintName}}}", ctx => ctx.RequestServices.GetRequiredService<SpaIndexDocument>().WriteAsync(ctx))
            // GET/HEAD only, like MapFallbackToFile: a wrong method on an API route stays a 405 instead of being swallowed.
            .WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head]));
}

/// <summary><c>wwwroot/index.html</c> with the branding applied, rendered once (branding is deploy-time configuration).</summary>
public sealed partial class SpaIndexDocument(IWebHostEnvironment env, IOptions<BrandingOptions> branding)
{
    public const string BootstrapElementId = "denoise-branding";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private string? _html;

    public string Html => _html ??= Render(ReadTemplate(env), branding.Value);

    public Task WriteAsync(HttpContext ctx)
    {
        ctx.Response.StatusCode = StatusCodes.Status200OK;
        ctx.Response.ContentType = "text/html; charset=utf-8";
        // Revalidated on every load so a rollout (or a branding change) is picked up at once.
        ctx.Response.Headers.CacheControl = "no-cache";
        return HttpMethods.IsHead(ctx.Request.Method) ? Task.CompletedTask : ctx.Response.WriteAsync(Html, ctx.RequestAborted);
    }

    public static string Render(string template, BrandingOptions b)
    {
        var title = $"<title>{HtmlEncoder.Default.Encode(b.Name)}</title>";
        var html = Title().Replace(template, _ => title, 1);
        var head = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        if (head < 0) return html;
        // The SPA reads this before its first render (web/src/app/branding.ts), so it never shows the built-in brand while
        // /auth/branding would still be in flight. The default JSON encoder escapes <, > and &, so it cannot end the script.
        var json = JsonSerializer.Serialize(Endpoints.BrandingEndpoints.ToResponse(b), JsonOptions);
        return html.Insert(head, (AccentStyle(b) ?? string.Empty) + $"<script id=\"{BootstrapElementId}\" type=\"application/json\">{json}</script>");
    }

    /// <summary>The colours are validated as <c>#RRGGBB</c> at start-up (<see cref="BrandingOptionsValidator"/>), so they are safe to inline.</summary>
    private static string? AccentStyle(BrandingOptions b)
    {
        var light = Hex(b.AccentColor);
        var dark = Hex(b.AccentColorDark);
        if (light is null && dark is null) return null;
        var vars = (light is null ? string.Empty : $"--brand-accent:{light};") + (dark is null ? string.Empty : $"--brand-accent-dark:{dark};");
        return $"<style id=\"brand\">:root{{{vars}}}</style>";
    }

    private static string? Hex(string? value) => string.IsNullOrWhiteSpace(value) || !BrandingOptions.HexColor().IsMatch(value.Trim()) ? null : value.Trim();

    private static string ReadTemplate(IWebHostEnvironment env)
    {
        using var stream = env.WebRootFileProvider.GetFileInfo("index.html").CreateReadStream();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [GeneratedRegex("<title>.*?</title>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex Title();
}

/// <summary>Rejects catch-all values whose first segment belongs to the server (<c>api</c>, <c>auth</c>, <c>healthz</c>, <c>openapi</c>).</summary>
public sealed class SpaPathConstraint : IRouteConstraint
{
    private static readonly string[] Reserved = ["api", "auth", "healthz", "openapi"];

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
    {
        if (!values.TryGetValue(routeKey, out var value) || value?.ToString() is not { Length: > 0 } path) return true;
        var slash = path.IndexOf('/', StringComparison.Ordinal);
        var first = slash < 0 ? path : path[..slash];
        return !Reserved.Contains(first, StringComparer.OrdinalIgnoreCase);
    }
}
