using System.Net;
using DeNoise.Contracts;
using DeNoise.Integration.Tests.Milestone4;
using DeNoise.Integration.Tests.Support;

namespace DeNoise.Integration.Tests.Whitelabel;

/// <summary>ADR-19: the UI reads the brand anonymously (login page) and the running version once signed in.</summary>
[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class BrandingApiTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Signed_in_users_see_the_version_and_everyone_sees_the_configured_brand()
    {
        await using var api = await ApiFixture.CreateAsync(postgres, "branding", new Dictionary<string, string?>
        {
            ["Branding:ProductName"] = "Acme Ops",
            ["Branding:AccentColor"] = "#0B5CAD",
        });

        using var anonymous = api.Client();
        var brand = await anonymous.GetAsync<BrandingResponse>("/auth/branding");
        brand.Should().Be(new BrandingResponse("Acme Ops", null, "#0B5CAD", null));
        using (var about = await anonymous.RawAsync(HttpMethod.Get, "/api/v1/about"))
        {
            about.StatusCode.Should().Be(HttpStatusCode.Unauthorized, "the version is not disclosed before sign-in");
        }

        using var viewer = await api.LoginAsync("viewer");
        var version = (await viewer.GetAsync<AboutResponse>("/api/v1/about"))!.Version;
        version.Should().Be("dev", "a build without the release VERSION argument reports dev");
    }
}
