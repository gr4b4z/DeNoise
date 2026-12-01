using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DeNoise.Contract.Tests;

/// <summary>
/// The Api image serves the SPA from <c>wwwroot</c> (build/Dockerfile): client routes fall back to <c>index.html</c>, server
/// prefixes never do, and a host without a built SPA behaves exactly as before. Runs without a database.
/// </summary>
[Trait("Category", "Unit")]
public sealed class SpaHostingTests : IAsyncLifetime
{
    private const string ConnectionString = "Host=localhost;Port=1;Database=x;Username=x;Password=x;Timeout=1";
    private const string IndexMarker = "<meta name=\"spa-test\" content=\"1\">";
    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("denoise-wwwroot-");
    private WebApplicationFactory<DeNoise.Api.ApiHost> _withSpa = null!;
    private WebApplicationFactory<DeNoise.Api.ApiHost> _withoutSpa = null!;
    private WebApplicationFactory<DeNoise.Api.ApiHost> _branded = null!;

    public Task InitializeAsync()
    {
        File.WriteAllText(Path.Combine(_webRoot.FullName, "index.html"), $"<!doctype html><html><head>{IndexMarker}<title>DeNoise</title></head><body></body></html>");
        Directory.CreateDirectory(Path.Combine(_webRoot.FullName, "assets"));
        File.WriteAllText(Path.Combine(_webRoot.FullName, "assets", "index-abc123.js"), "console.log('spa');");

        _withSpa = new WebApplicationFactory<DeNoise.Api.ApiHost>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:DeNoise", ConnectionString);
            b.UseWebRoot(_webRoot.FullName);
        });
        _withoutSpa = new WebApplicationFactory<DeNoise.Api.ApiHost>().WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:DeNoise", ConnectionString));
        _branded = new WebApplicationFactory<DeNoise.Api.ApiHost>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:DeNoise", ConnectionString);
            b.UseSetting("Branding:ProductName", "Acme <Ops> & Co");
            b.UseSetting("Branding:LogoUrl", "https://cdn.acme.example/logo.svg");
            b.UseSetting("Branding:AccentColor", "#0b5cad");
            b.UseSetting("Branding:AccentColorDark", "#7DB4FF");
            b.UseWebRoot(_webRoot.FullName);
        });
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _withSpa.DisposeAsync();
        await _withoutSpa.DisposeAsync();
        await _branded.DisposeAsync();
        _webRoot.Delete(recursive: true);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/queue")]
    [InlineData("/episodes/0b7c8f6e-1d2a-4c55-9f00-6a1f2b3c4d5e")]
    [InlineData("/apis-are-not-reserved")]
    public async Task Client_routes_return_index_html_without_caching(string path)
    {
        using var client = _withSpa.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
        (await response.Content.ReadAsStringAsync()).Should().Contain(IndexMarker);
        response.Headers.CacheControl!.NoCache.Should().BeTrue();
    }

    [Fact]
    public async Task Fingerprinted_assets_are_served_as_immutable()
    {
        using var client = _withSpa.CreateClient();
        using var response = await client.GetAsync(new Uri("/assets/index-abc123.js", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().Should().Contain("immutable");
    }

    [Theory]
    [InlineData("/assets/missing.js")]
    [InlineData("/api/v1/does-not-exist")]
    [InlineData("/API/v1/does-not-exist")]
    [InlineData("/auth/does-not-exist")]
    [InlineData("/healthz/does-not-exist")]
    [InlineData("/openapi/does-not-exist")]
    public async Task Missing_files_and_server_prefixes_never_fall_back_to_the_spa(string path)
    {
        using var client = _withSpa.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().NotContain(IndexMarker);
    }

    [Fact]
    public async Task Api_routes_keep_working_next_to_the_spa()
    {
        using var client = _withSpa.CreateClient();
        using var openApi = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));
        using var wrongMethod = await client.DeleteAsync(new Uri("/auth/login", UriKind.Relative));

        openApi.StatusCode.Should().Be(HttpStatusCode.OK);
        openApi.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        wrongMethod.StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Without_a_built_spa_the_host_starts_and_unknown_paths_stay_404()
    {
        using var client = _withoutSpa.CreateClient();
        using var root = await client.GetAsync(new Uri("/", UriKind.Relative));
        using var route = await client.GetAsync(new Uri("/queue", UriKind.Relative));

        root.StatusCode.Should().Be(HttpStatusCode.NotFound);
        route.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Index_html_carries_the_built_in_name_and_no_accent_override_by_default()
    {
        using var client = _withSpa.CreateClient();
        var html = await client.GetStringAsync(new Uri("/queue", UriKind.Relative));

        html.Should().Contain("<title>DeNoise</title>").And.NotContain("id=\"brand\"");
        html.Should().Contain("<script id=\"denoise-branding\" type=\"application/json\">{\"productName\":\"DeNoise\",\"logoUrl\":null,\"accentColor\":null,\"accentColorDark\":null}</script></head>");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/queue")]
    public async Task Index_html_is_branded_so_the_first_paint_shows_the_product_name_and_accent(string path)
    {
        using var client = _branded.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoCache.Should().BeTrue();
        html.Should().Contain("<title>Acme &lt;Ops&gt; &amp; Co</title>", "the name is HTML-encoded").And.NotContain("<title>DeNoise</title>");
        html.Should().Contain("<style id=\"brand\">:root{--brand-accent:#0b5cad;--brand-accent-dark:#7DB4FF;}</style><script id=\"denoise-branding\" type=\"application/json\">");
        var json = html[(html.IndexOf("application/json\">", StringComparison.Ordinal) + "application/json\">".Length)..html.IndexOf("</script></head>", StringComparison.Ordinal)];
        json.Should().NotContain("<").And.NotContain(">").And.NotContain("&", "the embedded brand cannot close the script element");
        var brand = System.Text.Json.JsonElement.Parse(json);
        brand.GetProperty("productName").GetString().Should().Be("Acme <Ops> & Co");
        brand.GetProperty("logoUrl").GetString().Should().Be("https://cdn.acme.example/logo.svg");
        brand.GetProperty("accentColor").GetString().Should().Be("#0B5CAD");
        html.Should().Contain(IndexMarker);
    }

    [Fact]
    public async Task Branding_endpoint_is_anonymous_and_reports_the_configured_brand()
    {
        using var client = _branded.CreateClient();
        using var response = await client.GetAsync(new Uri("/auth/branding", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = System.Text.Json.JsonElement.Parse(await response.Content.ReadAsStringAsync());
        body.GetProperty("productName").GetString().Should().Be("Acme <Ops> & Co");
        body.GetProperty("logoUrl").GetString().Should().Be("https://cdn.acme.example/logo.svg");
        body.GetProperty("accentColor").GetString().Should().Be("#0B5CAD");
        body.GetProperty("accentColorDark").GetString().Should().Be("#7DB4FF");
    }

    [Fact]
    public async Task Branding_endpoint_reports_the_built_in_brand_when_nothing_is_configured()
    {
        using var client = _withoutSpa.CreateClient();
        var body = System.Text.Json.JsonElement.Parse(await client.GetStringAsync(new Uri("/auth/branding", UriKind.Relative)));

        body.GetProperty("productName").GetString().Should().Be("DeNoise");
        body.GetProperty("logoUrl").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        body.GetProperty("accentColor").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
        body.GetProperty("accentColorDark").ValueKind.Should().Be(System.Text.Json.JsonValueKind.Null);
    }

    [Fact]
    public async Task About_requires_a_signed_in_user()
    {
        using var client = _withoutSpa.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/v1/about", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Branding:AccentColor", "#FFCC00")]
    [InlineData("Branding:LogoUrl", "javascript:alert(1)")]
    [InlineData("Branding:ProductName", "Acme\r\nBcc: x@example.test")]
    public async Task An_invalid_brand_fails_start_up(string key, string value)
    {
        await using var factory = new WebApplicationFactory<DeNoise.Api.ApiHost>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:DeNoise", ConnectionString);
            b.UseSetting(key, value);
        });

        var start = () => factory.CreateClient();

        start.Should().Throw<Microsoft.Extensions.Options.OptionsValidationException>().Which.Message.Should().Contain(key);
    }
}
