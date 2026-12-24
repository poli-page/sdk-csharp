using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Xunit;

namespace PoliPage.Tests;

public sealed class DocumentDescriptorTests
{
    private const string SampleJson = """
        {
            "documentId": "doc_abc123",
            "organizationId": "org_xyz",
            "projectId": "prj_b",
            "projectSlug": "billing",
            "templateId": "tpl_i",
            "templateSlug": "invoice",
            "environment": "live",
            "apiKeyId": "key_42",
            "format": "pdf",
            "orientation": "landscape",
            "locale": "fr-FR",
            "pageCount": 3,
            "sizeBytes": 12345,
            "createdAt": "2026-06-03T10:00:00Z",
            "presignedPdfUrl": "https://placeholder.invalid/doc_abc123.pdf",
            "expiresAt": "2026-06-03T10:15:00Z"
        }
        """;

#pragma warning disable CA1869
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new System.Text.Json.Serialization.JsonStringEnumConverter<Orientation>(JsonNamingPolicy.CamelCase),
        },
    };
#pragma warning restore CA1869

    [Fact]
    public void Deserialise_reads_back_any_environment_name_unchanged()
    {
        var json = SampleJson.Replace("\"environment\": \"live\"", "\"environment\": \"staging\"", StringComparison.Ordinal);

#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(json, Options);
#pragma warning restore IL2026, IL3050

        d!.Environment.Should().Be("staging", "environment is an open set: any name the API returns passes through");
    }

    [Fact]
    public void Deserialise_populates_sha256()
    {
        var json = SampleJson.Replace(
            "\"sizeBytes\": 12345,",
            "\"sizeBytes\": 12345, \"sha256\": \"ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad\",",
            StringComparison.Ordinal);

#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(json, Options);
#pragma warning restore IL2026, IL3050

        d!.Sha256.Should().Be("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
    }

    [Fact]
    public void Deserialise_reads_a_null_sha256()
    {
        var json = SampleJson.Replace("\"sizeBytes\": 12345,", "\"sizeBytes\": 12345, \"sha256\": null,", StringComparison.Ordinal);

#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(json, Options);
#pragma warning restore IL2026, IL3050

        d!.Sha256.Should().BeNull("a document with no recorded hash has a null sha256");
    }

    [Fact]
    public void Deserialise_reads_a_descriptor_with_no_sha256_key_with_a_null_sha256()
    {
        SampleJson.Should().NotContain("sha256", "the sample is what an API older than 0.19 sends");

#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(SampleJson, Options);
#pragma warning restore IL2026, IL3050

        d!.Sha256.Should().BeNull();
        d.DocumentId.Should().Be("doc_abc123");
    }

    [Fact]
    public void Has_no_Version_property()
    {
        typeof(DocumentDescriptor).GetProperty("Version").Should().BeNull("versions are gone from the contract");
    }

    [Fact]
    public void Deserialise_populates_apiKeyId()
    {
#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(SampleJson, Options);
#pragma warning restore IL2026, IL3050

        d!.ApiKeyId.Should().Be("key_42");
    }

    [Fact]
    public void Deserialise_populates_orientation_as_enum()
    {
#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(SampleJson, Options);
#pragma warning restore IL2026, IL3050

        d!.Orientation.Should().Be(PoliPage.Orientation.Landscape);
    }

    [Fact]
    public void Deserialise_populates_locale()
    {
#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(SampleJson, Options);
#pragma warning restore IL2026, IL3050

        d!.Locale.Should().Be("fr-FR");
    }

    [Fact]
    public void Deserialise_populates_createdAt()
    {
#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(SampleJson, Options);
#pragma warning restore IL2026, IL3050

        d!.CreatedAt.Should().Be(DateTimeOffset.Parse("2026-06-03T10:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Deserialise_populates_expiresAt()
    {
#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(SampleJson, Options);
#pragma warning restore IL2026, IL3050

        d!.ExpiresAt.Should().Be(DateTimeOffset.Parse("2026-06-03T10:15:00Z", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("\"deleteAfter\": \"2026-12-27T10:00:00.000Z\", \"storage\": \"ephemeral\",", "2026-12-27T10:00:00Z", "ephemeral")]
    [InlineData("\"deleteAfter\": null, \"storage\": \"permanent\",", null, "permanent")]
    [InlineData("\"deleteAfter\": null, \"storage\": \"cold-archive\",", null, "cold-archive")]
    [InlineData("", null, null)]
    public void Deserialise_reads_deleteAfter_and_storage_as_sent(string fields, string? deleteAfter, string? storage)
    {
        // Why: storage is an open set (SDK spec §10), so an unknown value is kept as is; an
        // absent key (an API older than 0.26) reads as null, never an invented default.
        var json = SampleJson.Replace("\"sizeBytes\": 12345,", "\"sizeBytes\": 12345, " + fields, StringComparison.Ordinal);

#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(json, Options);
#pragma warning restore IL2026, IL3050

        d!.DeleteAfter.Should().Be(
            deleteAfter is null ? null : DateTimeOffset.Parse(deleteAfter, System.Globalization.CultureInfo.InvariantCulture));
        d.Storage.Should().Be(storage);
    }

    public static TheoryData<string?, Diagnostic[]?> SentDiagnostics => new()
    {
        { "[]", [] },
        {
            """[{"kind":"clipped","message":"Content is clipped","elementId":"total"}]""",
            [new() { Kind = "clipped", Message = "Content is clipped", ElementId = "total" }]
        },
        {
            """[{"kind":"missing-asset","message":"Asset not found","path":"images/logo.png"}]""",
            [new() { Kind = "missing-asset", Message = "Asset not found", Path = "images/logo.png" }]
        },
        {
            """[{"kind":"dropped-font","message":"Font was dropped","path":"fonts/brand.woff2"}]""",
            [new() { Kind = "dropped-font", Message = "Font was dropped", Path = "fonts/brand.woff2" }]
        },
        {
            """[{"kind":"a-later-kind","message":"Something new"}]""",
            [new() { Kind = "a-later-kind", Message = "Something new" }]
        },
        { null, null },
    };

    [Theory]
    [MemberData(nameof(SentDiagnostics))]
    public void Diagnostics_are_read_and_written_back_as_sent(string? sent, Diagnostic[]? expected)
    {
        var json = sent is null
            ? SampleJson
            : SampleJson.Replace("\"sizeBytes\": 12345,", $"\"sizeBytes\": 12345, \"diagnostics\": {sent},", StringComparison.Ordinal);

#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(json, Options);
        var written = JsonSerializer.SerializeToNode(d, Options)!.AsObject();
#pragma warning restore IL2026, IL3050

        Assert.Equal(expected, d!.Diagnostics);
        written.ContainsKey("diagnostics").Should().Be(sent is not null, "an absent field is never written as an invented value");
        JsonNode.DeepEquals(written["diagnostics"], sent is null ? null : JsonNode.Parse(sent))
            .Should().BeTrue("a field the API did not send inside an entry is not written either");
    }

    [Fact]
    public void Deserialise_tolerates_null_optionals()
    {
        const string MinimalJson = """
            {
                "documentId": "doc_min",
                "organizationId": "org_min",
                "environment": "live",
                "format": "pdf",
                "pageCount": 1,
                "sizeBytes": 1,
                "createdAt": "2026-06-03T10:00:00Z",
                "presignedPdfUrl": "https://x.invalid/d.pdf",
                "expiresAt": "2026-06-03T10:15:00Z"
            }
            """;

#pragma warning disable IL2026, IL3050
        var d = JsonSerializer.Deserialize<DocumentDescriptor>(MinimalJson, Options);
#pragma warning restore IL2026, IL3050

        d!.ApiKeyId.Should().BeNull();
        d.Orientation.Should().BeNull();
        d.Locale.Should().BeNull();
    }
}
