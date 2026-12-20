using FluentAssertions;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace PoliPage.Tests;

public sealed class AuthTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly PoliPageClient _client;

    public AuthTests()
    {
        _client = new PoliPageClient(new PoliPageClientOptions
        {
            ApiKey = "pp_sandbox_unit",
            BaseUrl = new Uri(_server.Url!),
            MaxRetries = 0,
        });
    }

    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
    }

    private void Stub(int status, string json)
        => _server.Given(Request.Create().WithPath("/v1/me").UsingGet())
                  .RespondWith(Response.Create()
                      .WithStatusCode(status)
                      .WithHeader("Content-Type", "application/json")
                      .WithBody(json));

    [Fact]
    public async Task WhoAmIAsync_returns_the_identity_of_a_standard_key()
    {
        Stub(200, """
            {"auth":{"mode":"api-key","keyType":"standard","environment":"sandbox","role":null,
             "expiresAt":"2027-03-01T00:00:00.000Z","projects":["billing"],"serviceAccount":null},
             "user":null,
             "key":{"id":"k1","name":"Billing service","prefix":"pp_sandbox_","preview":"pp_sandbox_3f9a...d7e8",
             "createdAt":"2026-09-29T10:00:00.000Z","lastUsedAt":null},
             "org":{"id":"o1","slug":"acme","name":"Acme","tier":"pro","lifecycleStatus":"active"}}
            """);

        var identity = await _client.Auth.WhoAmIAsync();

        identity.Auth.Mode.Should().Be("api-key");
        identity.Auth.KeyType.Should().Be("standard");
        identity.Auth.Environment.Should().Be("sandbox");
        identity.Auth.ExpiresAt.Should().Be(DateTimeOffset.Parse("2027-03-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        identity.Auth.Projects.Should().Equal("billing");
        identity.Auth.ServiceAccount.Should().BeNull();
        identity.Key!.Name.Should().Be("Billing service");
        identity.Key.CreatedAt.Should().Be(DateTimeOffset.Parse("2026-09-29T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
        identity.Key.LastUsedAt.Should().BeNull();
        identity.Org!.Slug.Should().Be("acme");
        identity.Org.LifecycleStatus.Should().Be("active");
        var request = _server.LogEntries.Should().ContainSingle().Subject.RequestMessage!;
        request.Headers!["Authorization"].Should().Equal("Bearer pp_sandbox_unit");
    }

    [Fact]
    public async Task WhoAmIAsync_returns_the_service_account_of_a_service_key()
    {
        Stub(200, """
            {"auth":{"mode":"api-key","keyType":"service","environment":null,"role":null,"expiresAt":null,
             "projects":null,"serviceAccount":{"id":"sa1","name":"CI"}},"user":null,"key":null,"org":null}
            """);

        var identity = await _client.Auth.WhoAmIAsync();

        identity.Auth.ServiceAccount.Should().Be(new IdentityServiceAccount { Id = "sa1", Name = "CI" });
        identity.Auth.Projects.Should().BeNull();
        identity.Key.Should().BeNull();
        identity.Org.Should().BeNull();
    }

    [Fact]
    public async Task WhoAmIAsync_maps_a_401_to_an_auth_error()
    {
        Stub(401, """{"error":"INVALID_API_KEY","detail":"invalid key"}""");

        var act = () => _client.Auth.WhoAmIAsync();

        var error = (await act.Should().ThrowAsync<PoliPageAuthException>()).Which;
        error.Code.Should().Be(PoliPageErrorCode.InvalidApiKey);
    }
}
