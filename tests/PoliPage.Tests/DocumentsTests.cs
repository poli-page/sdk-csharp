using System.Text;
using System.Text.Json;
using FluentAssertions;
using PoliPage.Tests.Contract;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using Xunit;

namespace PoliPage.Tests;

public sealed class DocumentsTests
{
    private static readonly byte[] PdfMagicBytes = [0x25, 0x50, 0x44, 0x46];

    private sealed record TestHarness(WireMockServer Server, PoliPageClient Client) : IDisposable
    {
        public void Dispose()
        {
            Client.Dispose();
            Server.Dispose();
        }
    }

    private static TestHarness StartHarness()
    {
        var server = WireMockServer.Start();
        var client = new PoliPageClient(new PoliPageClientOptions
        {
            ApiKey = "pp_sandbox_unit",
            BaseUrl = new Uri(server.Url!),
            MaxRetries = 0, // these tests don't exercise retry — keep them fast
        });
        return new TestHarness(server, client);
    }

    private const string SampleDescriptorJson = """
        {
            "documentId": "doc_abc123",
            "organizationId": "org_xyz",
            "projectSlug": "billing",
            "templateSlug": "invoice",
            "environment": "sandbox",
            "format": "pdf",
            "pageCount": 3,
            "sizeBytes": 12345,
            "createdAt": "2026-06-03T10:00:00Z",
            "presignedPdfUrl": "https://placeholder.invalid/doc_abc123.pdf",
            "expiresAt": "2026-06-03T10:15:00Z"
        }
        """;

    // ------------------------------------------------------------------ //
    // GetAsync
    // ------------------------------------------------------------------ //

    [Fact]
    public async Task GetAsync_returns_DocumentDescriptor_for_existing_document()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody(SampleDescriptorJson));

        var descriptor = await harness.Client.Documents.GetAsync("doc_abc123");

        descriptor.DocumentId.Should().Be("doc_abc123");
        descriptor.PageCount.Should().Be(3);
        descriptor.PresignedPdfUrl.Should().Be("https://placeholder.invalid/doc_abc123.pdf");
    }

    [Fact]
    public async Task GetAsync_sends_GET_with_Authorization_Bearer()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody(SampleDescriptorJson));

        await harness.Client.Documents.GetAsync("doc_abc123");

        var entry = harness.Server.LogEntries.Should().ContainSingle().Subject;
        entry.RequestMessage!.Method.Should().Be("GET");
        entry.RequestMessage!.Path.Should().Be("/v1/documents/doc_abc123");
        entry.RequestMessage!.Headers!["Authorization"].Should().Contain("Bearer pp_sandbox_unit");
        entry.RequestMessage!.Headers["Accept"].Should().Contain("application/json");
    }

    [Fact]
    public async Task GetAsync_descriptor_carries_working_Downloader()
    {
        // Round-trip: GetAsync → DownloadPdfAsync via the same WireMock instance.
        using var harness = StartHarness();
        var presignedUrl = $"{harness.Server.Url}/storage/doc_abc.pdf";
        var descriptorJson = SampleDescriptorJson.Replace(
            "https://placeholder.invalid/doc_abc123.pdf", presignedUrl, StringComparison.Ordinal);

        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody(descriptorJson));

        harness.Server.Given(Request.Create().WithPath("/storage/doc_abc.pdf").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/pdf")
                   .WithBody(PdfMagicBytes));

        var descriptor = await harness.Client.Documents.GetAsync("doc_abc123");
        var pdf = await descriptor.DownloadPdfAsync();

        pdf[..4].Should().Equal(0x25, 0x50, 0x44, 0x46);
    }

    [Fact]
    public async Task GetAsync_propagates_404_as_PoliPageNotFoundException()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_missing").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(404)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody("""{"error":"DOCUMENT_NOT_FOUND","detail":"no such document"}"""));

        var act = async () => await harness.Client.Documents.GetAsync("doc_missing");

        var ex = await act.Should().ThrowAsync<PoliPageNotFoundException>();
        ex.Which.Code.Should().Be("DOCUMENT_NOT_FOUND");
    }

    [Fact]
    public async Task GetAsync_propagates_410_as_PoliPageGoneException()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_deleted").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(410)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody("""{"error":"DOCUMENT_GONE","detail":"soft-deleted"}"""));

        var act = async () => await harness.Client.Documents.GetAsync("doc_deleted");

        var ex = await act.Should().ThrowAsync<PoliPageGoneException>();
        ex.Which.Code.Should().Be(PoliPageErrorCode.DocumentGone);
    }

    [Fact]
    public async Task GetAsync_throws_ArgumentNullException_on_null_id()
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.GetAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("documentId");
    }

    // ------------------------------------------------------------------ //
    // DeleteAsync
    // ------------------------------------------------------------------ //

    [Fact]
    public async Task DeleteAsync_sends_DELETE_to_documents_id()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123").UsingDelete())
               .RespondWith(Response.Create().WithStatusCode(204));

        await harness.Client.Documents.DeleteAsync("doc_abc123");

        var entry = harness.Server.LogEntries.Should().ContainSingle().Subject;
        entry.RequestMessage!.Method.Should().Be("DELETE");
        entry.RequestMessage!.Path.Should().Be("/v1/documents/doc_abc123");
    }

    [Fact]
    public async Task DeleteAsync_returns_void_on_204()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123").UsingDelete())
               .RespondWith(Response.Create().WithStatusCode(204));

        var act = async () => await harness.Client.Documents.DeleteAsync("doc_abc123");

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task DeleteAsync_is_idempotent_a_second_delete_resolves_on_204()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123").UsingDelete())
               .RespondWith(Response.Create().WithStatusCode(204));

        await harness.Client.Documents.DeleteAsync("doc_abc123");
        var act = async () => await harness.Client.Documents.DeleteAsync("doc_abc123");

        await act.Should().NotThrowAsync("the API answers 204 for an already-deleted document too");
        harness.Server.LogEntries.Should().HaveCount(2);
    }

    [Fact]
    public async Task DeleteAsync_throws_PoliPageNotFoundException_on_404()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_missing").UsingDelete())
               .RespondWith(Response.Create()
                   .WithStatusCode(404)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody("""{"error":"NOT_FOUND","detail":"no such document"}"""));

        var act = async () => await harness.Client.Documents.DeleteAsync("doc_missing");

        await act.Should().ThrowAsync<PoliPageNotFoundException>();
    }

    [Fact]
    public async Task DeleteAsync_throws_ArgumentNullException_on_null_id()
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.DeleteAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("documentId");
    }

    // ------------------------------------------------------------------ //
    // PreviewAsync
    // ------------------------------------------------------------------ //

    [Fact]
    public async Task PreviewAsync_returns_HTML_body_and_PageCount_header()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123/preview").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "text/html")
                   .WithHeader("X-Document-Page-Count", "7")
                   .WithBody("<html><body>preview body</body></html>"));

        var result = await harness.Client.Documents.PreviewAsync("doc_abc123");

        result.Html.Should().Be("<html><body>preview body</body></html>");
        result.PageCount.Should().Be(7);
    }

    [Fact]
    public async Task PreviewAsync_returns_zero_PageCount_when_header_missing()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123/preview").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "text/html")
                   .WithBody("<html></html>"));

        var result = await harness.Client.Documents.PreviewAsync("doc_abc123");

        result.PageCount.Should().Be(0, "missing X-Document-Page-Count must not throw");
    }

    [Fact]
    public async Task PreviewAsync_returns_zero_PageCount_when_header_malformed()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123/preview").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "text/html")
                   .WithHeader("X-Document-Page-Count", "not-a-number")
                   .WithBody("<html></html>"));

        var result = await harness.Client.Documents.PreviewAsync("doc_abc123");

        result.PageCount.Should().Be(0, "malformed header value must not throw");
    }

    [Fact]
    public async Task PreviewAsync_sends_Accept_text_html()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123/preview").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "text/html")
                   .WithHeader("X-Document-Page-Count", "1")
                   .WithBody("<html></html>"));

        await harness.Client.Documents.PreviewAsync("doc_abc123");

        var entry = harness.Server.LogEntries.Should().ContainSingle().Subject;
        entry.RequestMessage!.Headers!["Accept"].Should().Contain("text/html");
    }

    [Fact]
    public async Task PreviewAsync_throws_PoliPageNotFoundException_on_404()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_missing/preview").UsingGet())
               .RespondWith(Response.Create()
                   .WithStatusCode(404)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody("""{"error":"DOCUMENT_NOT_FOUND","detail":"no such document"}"""));

        var act = async () => await harness.Client.Documents.PreviewAsync("doc_missing");

        await act.Should().ThrowAsync<PoliPageNotFoundException>();
    }

    [Fact]
    public async Task PreviewAsync_throws_ArgumentNullException_on_null_id()
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.PreviewAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("documentId");
    }

    // ------------------------------------------------------------------ //
    // ThumbnailsAsync
    // ------------------------------------------------------------------ //

    private const string SampleThumbnailsJson = """
        {
            "thumbnails": [
                { "page": 1, "width": 320, "height": 452, "contentType": "image/png", "data": "iVBOR..." },
                { "page": 2, "width": 320, "height": 452, "contentType": "image/png", "data": "iVBOR..." }
            ]
        }
        """;

    [Fact]
    public async Task ThumbnailsAsync_returns_Thumbnail_array_from_wire_envelope()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123/thumbnails").UsingPost())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody(SampleThumbnailsJson));

        var thumbs = await harness.Client.Documents.ThumbnailsAsync(
            "doc_abc123",
            new ThumbnailOptions { Width = 320, Format = ThumbnailFormat.Png });

        thumbs.Should().HaveCount(2);
        thumbs[0].Page.Should().Be(1);
        thumbs[0].Width.Should().Be(320);
        thumbs[0].ContentType.Should().Be("image/png");
        thumbs[0].Data.Should().StartWith("iVBOR");
        thumbs[1].Page.Should().Be(2);
    }

    [Fact]
    public async Task ThumbnailsAsync_serializes_options_inside_thumbnails_envelope_with_lowercase_format()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123/thumbnails").UsingPost())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody(SampleThumbnailsJson));

        await harness.Client.Documents.ThumbnailsAsync(
            "doc_abc123",
            new ThumbnailOptions { Width = 320, Format = ThumbnailFormat.Jpeg });

        var entry = harness.Server.LogEntries.Should().ContainSingle().Subject;
        var body = JsonDocument.Parse(entry.RequestMessage!.Body!).RootElement;

        // Wire shape: { "thumbnails": { width, format, ... } } — see sdk-node/src/documents.ts:95-99.
        body.TryGetProperty("thumbnails", out var inner).Should().BeTrue(
            "the deployed API expects the options nested under a 'thumbnails' key");
        inner.GetProperty("width").GetInt32().Should().Be(320);
        inner.GetProperty("format").GetString().Should().Be("jpeg",
            "ThumbnailFormat must serialise as a camelCase lowercase string for the wire");
    }

    [Fact]
    public async Task ThumbnailsAsync_returns_empty_list_when_envelope_has_no_thumbnails()
    {
        using var harness = StartHarness();
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_empty/thumbnails").UsingPost())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody("{\"thumbnails\":[]}"));

        var thumbs = await harness.Client.Documents.ThumbnailsAsync(
            "doc_empty",
            new ThumbnailOptions());

        thumbs.Should().BeEmpty();
    }

    private static void StubThumbnails(TestHarness harness)
    {
        harness.Server.Given(Request.Create().WithPath("/v1/documents/doc_abc123/thumbnails").UsingPost())
               .RespondWith(Response.Create()
                   .WithStatusCode(200)
                   .WithHeader("Content-Type", "application/json")
                   .WithBody(SampleThumbnailsJson));
    }

    private static string SentBody(TestHarness harness)
        => harness.Server.LogEntries.Should().ContainSingle().Subject.RequestMessage!.Body!;

    [Fact]
    public async Task ThumbnailsAsync_with_no_options_sends_an_empty_object()
    {
        using var harness = StartHarness();
        StubThumbnails(harness);

        var thumbs = await harness.Client.Documents.ThumbnailsAsync("doc_abc123");

        thumbs.Should().HaveCount(2);
        SentBody(harness).Should().Be("{}", "every API default applies when no option is set");
    }

    [Fact]
    public async Task ThumbnailsAsync_with_all_options_unset_sends_an_empty_object()
    {
        using var harness = StartHarness();
        StubThumbnails(harness);

        await harness.Client.Documents.ThumbnailsAsync("doc_abc123", new ThumbnailOptions());

        SentBody(harness).Should().Be("{}");
    }

    [Theory]
    [InlineData("width")]
    [InlineData("format")]
    [InlineData("quality")]
    [InlineData("pages")]
    public async Task ThumbnailsAsync_sends_the_envelope_when_any_single_option_is_set(string option)
    {
        using var harness = StartHarness();
        StubThumbnails(harness);
        var thumbnailOptions = option switch
        {
            "width" => new ThumbnailOptions { Width = 320 },
            "format" => new ThumbnailOptions { Format = ThumbnailFormat.Png },
            "quality" => new ThumbnailOptions { Quality = 80 },
            _ => new ThumbnailOptions { Pages = [2] },
        };

        await harness.Client.Documents.ThumbnailsAsync("doc_abc123", thumbnailOptions);

        var inner = JsonDocument.Parse(SentBody(harness)).RootElement.GetProperty("thumbnails");
        inner.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo([option]);
    }

    [Fact]
    public async Task ThumbnailsAsync_sends_only_the_options_that_are_set()
    {
        using var harness = StartHarness();
        StubThumbnails(harness);

        await harness.Client.Documents.ThumbnailsAsync("doc_abc123", new ThumbnailOptions { Format = ThumbnailFormat.Webp });

        var inner = JsonDocument.Parse(SentBody(harness)).RootElement.GetProperty("thumbnails");
        inner.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(["format"]);
        inner.GetProperty("format").GetString().Should().Be("webp");
    }

    [Fact]
    public async Task ThumbnailsAsync_does_not_check_option_bounds_client_side()
    {
        using var harness = StartHarness();
        StubThumbnails(harness);

        await harness.Client.Documents.ThumbnailsAsync(
            "doc_abc123",
            new ThumbnailOptions { Width = 5000, Format = ThumbnailFormat.Png, Quality = 500 });

        var inner = JsonDocument.Parse(SentBody(harness)).RootElement.GetProperty("thumbnails");
        inner.GetProperty("width").GetInt32().Should().Be(5000, "the API answers 400 VALIDATION_ERROR; the SDK does not pre-check");
        inner.GetProperty("quality").GetInt32().Should().Be(500);
    }

    [Fact]
    public async Task ThumbnailsAsync_throws_ArgumentNullException_on_null_id()
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.ThumbnailsAsync(null!, new ThumbnailOptions());

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("documentId");
    }

    // ------------------------------------------------------------------ //
    // Document integrity: ProofAsync, VerifyAsync, VerifyBytesAsync, VerifyFileAsync
    // ------------------------------------------------------------------ //

    private const string AbcSha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    private const string EmptySha256 = "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";

    private const string MatchesJson = """
        {"matches":[{"documentId":"doc_abc123","projectSlug":"billing","templateSlug":null,
        "environment":"sandbox","createdAt":"2026-09-29T09:45:22.000Z","state":"available"}]}
        """;

    private const string ProofJson = """
        {"proof":{"iss":"https://api.poli.page","iat":1790000000,"type":"poli-page.document-proof","version":1,
        "document":{"id":"doc_abc123","organizationId":"org_xyz","projectId":null,"projectSlug":"billing",
        "templateSlug":null,"environment":"sandbox","createdAt":"2026-09-29T09:45:22.000Z","pageCount":2,
        "sizeBytes":38421,"format":"A4","state":"available"},
        "hashes":{"pdfSha256":"ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
        "dataSha256":null,"bundleHash":null},"engineVersion":null},
        "jws":"aaa.bbb.ccc"}
        """;

    private static string BodyOf(RecordedRequest request) => Encoding.UTF8.GetString(request.Body);

    private static string ExpectedBody(string sha256) => "{\"sha256\":\"" + sha256 + "\"}";

    [Fact]
    public async Task VerifyBytesAsync_of_abc_sends_its_SHA256()
    {
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, MatchesJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var result = await client.Documents.VerifyBytesAsync(Encoding.ASCII.GetBytes("abc"));

        server.Requests.Should().ContainSingle();
        server.Requests[0].Method.Should().Be("POST");
        server.Requests[0].Target.Should().Be("/v1/integrity/verify");
        BodyOf(server.Requests[0]).Should().Be(ExpectedBody(AbcSha256));
        result.Matches.Should().ContainSingle().Which.DocumentId.Should().Be("doc_abc123");
    }

    [Fact]
    public async Task VerifyBytesAsync_of_zero_bytes_sends_the_SHA256_of_the_empty_input()
    {
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, "{\"matches\":[]}")]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var result = await client.Documents.VerifyBytesAsync(ReadOnlyMemory<byte>.Empty);

        BodyOf(server.Requests.Single()).Should().Be(ExpectedBody(EmptySha256));
        result.Matches.Should().BeEmpty();
    }

    [Fact]
    public async Task VerifyBytesAsync_hashes_only_the_slice_it_is_given()
    {
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, "{\"matches\":[]}")]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));
        var buffer = Encoding.ASCII.GetBytes("xxabcxx");

        await client.Documents.VerifyBytesAsync(buffer.AsMemory(2, 3));

        BodyOf(server.Requests.Single()).Should().Be(ExpectedBody(AbcSha256), "the bytes around the slice are not part of it");
    }

    [Fact]
    public async Task VerifyAsync_sends_the_hash_as_given_and_a_POST_idempotency_key()
    {
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, "{\"matches\":[]}")]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        await client.Documents.VerifyAsync("ABC");

        BodyOf(server.Requests.Single()).Should().Be(ExpectedBody("ABC"), "the API validates the hash, not the SDK");
        server.Requests[0].Header("Idempotency-Key").Should().ContainSingle();
    }

    [Fact]
    public async Task VerifyAsync_returns_the_matches_and_keeps_a_state_it_does_not_know()
    {
        var json = MatchesJson.Replace("\"available\"", "\"sealed\"", StringComparison.Ordinal);
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, json)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var result = await client.Documents.VerifyAsync(AbcSha256);

        var match = result.Matches.Should().ContainSingle().Which;
        match.State.Should().Be("sealed");
        match.ProjectSlug.Should().Be("billing");
        match.TemplateSlug.Should().BeNull();
        match.Environment.Should().Be("sandbox");
        match.CreatedAt.Should().Be(DateTimeOffset.Parse("2026-09-29T09:45:22Z", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public async Task VerifyAsync_throws_ArgumentNullException_on_null_hash()
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.VerifyAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("sha256");
    }

    [Fact]
    public async Task ProofAsync_gets_the_proof_with_the_id_in_one_path_segment_and_no_idempotency_key()
    {
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, ProofJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var result = await client.Documents.ProofAsync("doc a/b");

        server.Requests.Should().ContainSingle();
        server.Requests[0].Method.Should().Be("GET");
        server.Requests[0].Target.Should().Be("/v1/documents/doc%20a%2Fb/proof");
        server.Requests[0].Header("Idempotency-Key").Should().BeNull();
        result.Jws.Should().Be("aaa.bbb.ccc");
        result.Proof.Iss.Should().Be("https://api.poli.page");
        result.Proof.Iat.Should().Be(1790000000);
        result.Proof.Type.Should().Be("poli-page.document-proof");
        result.Proof.Version.Should().Be(1);
        result.Proof.EngineVersion.Should().BeNull();
        result.Proof.Document.Id.Should().Be("doc_abc123");
        result.Proof.Document.ProjectId.Should().BeNull();
        result.Proof.Document.PageCount.Should().Be(2);
        result.Proof.Document.SizeBytes.Should().Be(38421);
        result.Proof.Document.State.Should().Be("available");
        result.Proof.Hashes.PdfSha256.Should().Be(AbcSha256);
        result.Proof.Hashes.DataSha256.Should().BeNull();
        result.Proof.Hashes.BundleHash.Should().BeNull();
    }

    [Fact]
    public async Task ProofAsync_reads_a_later_proof_with_an_unknown_field_state_and_version()
    {
        var json = ProofJson
            .Replace("\"version\":1", "\"version\":2,\"seal\":{\"ref\":\"x\"}", StringComparison.Ordinal)
            .Replace("\"available\"", "\"sealed\"", StringComparison.Ordinal);
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, json)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var result = await client.Documents.ProofAsync("doc_abc123");

        result.Proof.Version.Should().Be(2);
        result.Proof.Document.State.Should().Be("sealed");
    }

    [Fact]
    public async Task ProofAsync_on_a_200_that_is_not_JSON_is_invalid_response()
    {
        var notJson = new MockStep(200, [new("Content-Type", "text/plain")], Encoding.UTF8.GetBytes("not json"), null);
        await using var server = new MockServer(_ => [notJson]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var act = () => client.Documents.ProofAsync("doc_abc123");

        var thrown = await act.Should().ThrowAsync<PoliPageInvalidResponseException>();
        thrown.Which.Code.Should().Be(PoliPageErrorCode.InvalidResponse);
        thrown.Which.IsRetryable().Should().BeFalse();
    }

    [Fact]
    public async Task ProofAsync_throws_ArgumentNullException_on_null_id()
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.ProofAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("documentId");
    }

    private static void ShouldBeReadError(PoliPageException error)
    {
        error.Code.Should().Be(PoliPageErrorCode.IoError);
        error.Message.Should().StartWith("Failed to read file: ");
        error.InnerException.Should().NotBeNull();
        error.Message.Should().Be("Failed to read file: " + error.InnerException!.Message);
        error.StatusCode.Should().Be(0);
        error.RequestId.Should().BeNull();
        error.IsRetryable().Should().BeFalse();
        error.ToPayload().Status.Should().BeNull();
    }

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"polipage-verify-file-{Guid.NewGuid():N}");

        public TempDirectory() => Directory.CreateDirectory(Path);

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    [Fact]
    public async Task VerifyFileAsync_sends_the_SHA256_of_the_file_and_returns_the_matches()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "abc.pdf");
        await File.WriteAllBytesAsync(path, Encoding.ASCII.GetBytes("abc"));
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, MatchesJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var result = await client.Documents.VerifyFileAsync(path);

        server.Requests.Should().ContainSingle();
        BodyOf(server.Requests[0]).Should().Be(ExpectedBody(AbcSha256));
        result.Matches.Should().ContainSingle().Which.DocumentId.Should().Be("doc_abc123");
    }

    [Fact]
    public async Task VerifyFileAsync_of_a_missing_path_is_io_error_and_sends_no_request()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "missing.pdf");
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, MatchesJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var act = () => client.Documents.VerifyFileAsync(path);

        var thrown = await act.Should().ThrowAsync<PoliPageException>();
        ShouldBeReadError(thrown.Which);
        thrown.Which.InnerException.Should().BeAssignableTo<IOException>();
        server.Requests.Should().BeEmpty("a file that cannot be read costs no request");
    }

    [Fact]
    public async Task VerifyFileAsync_of_a_directory_is_io_error_not_a_regular_file_and_sends_no_request()
    {
        using var directory = new TempDirectory();
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, MatchesJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        var act = () => client.Documents.VerifyFileAsync(directory.Path);

        var thrown = await act.Should().ThrowAsync<PoliPageException>();
        ShouldBeReadError(thrown.Which);
        thrown.Which.Message.Should().Be($"Failed to read file: {directory.Path}: not a regular file");
        server.Requests.Should().BeEmpty();
    }

    [UnixFact]
    public async Task VerifyFileAsync_of_a_FIFO_is_io_error_at_once_and_is_never_opened()
    {
        using var directory = new TempDirectory();
        var fifo = Path.Combine(directory.Path, "pipe.pdf");
        using (var mkfifo = System.Diagnostics.Process.Start("mkfifo", [fifo])!)
        {
            await mkfifo.WaitForExitAsync();
            mkfifo.ExitCode.Should().Be(0, "mkfifo creates the FIFO");
        }

        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, MatchesJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        // Opening a FIFO with no writer blocks: a hang fails the test instead of the run.
        var act = () => client.Documents.VerifyFileAsync(fifo).WaitAsync(TimeSpan.FromSeconds(10));

        var thrown = await act.Should().ThrowAsync<PoliPageException>();
        ShouldBeReadError(thrown.Which);
        thrown.Which.Message.Should().Be($"Failed to read file: {fifo}: not a regular file");
        server.Requests.Should().BeEmpty();
    }

    [UnixFact]
    public async Task VerifyFileAsync_follows_a_symbolic_link_to_a_regular_file()
    {
        using var directory = new TempDirectory();
        var target = Path.Combine(directory.Path, "abc.pdf");
        var link = Path.Combine(directory.Path, "link.pdf");
        await File.WriteAllBytesAsync(target, Encoding.ASCII.GetBytes("abc"));
        File.CreateSymbolicLink(link, target);
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, MatchesJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));

        await client.Documents.VerifyFileAsync(link);

        BodyOf(server.Requests.Single()).Should().Be(ExpectedBody(AbcSha256));
    }

    [Fact]
    public async Task VerifyFileAsync_with_a_cancelled_token_is_aborted_and_sends_no_request()
    {
        using var directory = new TempDirectory();
        var path = Path.Combine(directory.Path, "abc.pdf");
        await File.WriteAllBytesAsync(path, Encoding.ASCII.GetBytes("abc"));
        await using var server = new MockServer(_ => [TransportTestSupport.JsonAnswer(200, MatchesJson)]);
        using var client = new PoliPageClient(TransportTestSupport.Options(server));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var act = () => client.Documents.VerifyFileAsync(path, cancellationToken: cts.Token);

        var thrown = await act.Should().ThrowAsync<PoliPageException>();
        thrown.Which.Code.Should().Be(PoliPageErrorCode.Aborted);
        server.Requests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task VerifyFileAsync_refuses_an_empty_path(string emptyPath)
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.VerifyFileAsync(emptyPath);

        await act.Should().ThrowAsync<ArgumentException>().WithParameterName("path");
    }

    [Fact]
    public async Task VerifyFileAsync_throws_ArgumentNullException_on_null_path()
    {
        using var harness = StartHarness();

        var act = async () => await harness.Client.Documents.VerifyFileAsync(null!);

        await act.Should().ThrowAsync<ArgumentNullException>().WithParameterName("path");
    }
}
