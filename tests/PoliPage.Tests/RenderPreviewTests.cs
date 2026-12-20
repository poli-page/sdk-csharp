using System.Text.Json;
using FluentAssertions;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace PoliPage.Tests;

public sealed class RenderPreviewTests : IDisposable
{
    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly PoliPageClient _client;

    public RenderPreviewTests()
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

    private static readonly RenderInput Input = new()
    {
        Project = "billing",
        Template = "invoice",
        Data = new Dictionary<string, object> { ["invoiceNumber"] = "INV-001" },
    };

    private void StubPreview(Func<IResponseBuilder, IResponseBuilder>? configure = null)
    {
        var response = Response.Create()
            .WithStatusCode(200)
            .WithHeader("Content-Type", "text/html; charset=utf-8")
            .WithHeader("X-Document-Page-Count", "2")
            .WithBody("<html><body>preview</body></html>");
        _server.Given(Request.Create().WithPath("/v1/preview").UsingPost())
               .RespondWith(configure is null ? response : configure(response));
    }

    [Fact]
    public async Task PreviewAsync_posts_the_input_and_returns_the_HTML_and_PageCount()
    {
        StubPreview();

        var result = await _client.Render.PreviewAsync(Input);

        result.Html.Should().Be("<html><body>preview</body></html>");
        result.PageCount.Should().Be(2);
        var request = _server.LogEntries.Should().ContainSingle().Subject.RequestMessage!;
        request.Headers!["Accept"].Should().Contain("text/html");
        request.Headers["Idempotency-Key"].Should().ContainSingle();
        using var body = JsonDocument.Parse(request.Body!);
        body.RootElement.GetProperty("project").GetString().Should().Be("billing");
        body.RootElement.GetProperty("template").GetString().Should().Be("invoice");
        body.RootElement.GetProperty("data").GetProperty("invoiceNumber").GetString().Should().Be("INV-001");
    }

    [Fact]
    public async Task PreviewAsync_sends_the_idempotency_key_of_the_options()
    {
        StubPreview();

        await _client.Render.PreviewAsync(Input, new RequestOptions { IdempotencyKey = "preview-key-1" });

        _server.LogEntries.Single().RequestMessage!.Headers!["Idempotency-Key"].Should().ContainSingle("preview-key-1");
    }

    [Fact]
    public async Task PreviewAsync_throws_ArgumentNullException_for_null_input()
    {
        var act = () => _client.Render.PreviewAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("input");
    }

    [Fact]
    public async Task PreviewAsync_maps_an_API_error()
    {
        _server.Given(Request.Create().WithPath("/v1/preview").UsingPost())
               .RespondWith(Response.Create()
                   .WithStatusCode(400)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody("""{"error":"MISSING_DATA","detail":"data is required"}"""));

        var act = () => _client.Render.PreviewAsync(Input);

        var error = (await act.Should().ThrowAsync<PoliPageValidationException>()).Which;
        error.Code.Should().Be(PoliPageErrorCode.MissingData);
    }
}
