using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>The document a <see cref="DocumentProof"/> is about.</summary>
public sealed record DocumentProofDocument
{
    /// <summary>Document identifier.</summary>
    [JsonPropertyName("id")] public required string Id { get; init; }

    /// <summary>Identifier of the organisation that owns the document.</summary>
    [JsonPropertyName("organizationId")] public required string OrganizationId { get; init; }

    /// <summary>Project identifier; <see langword="null"/> once the project is deleted or moved.</summary>
    [JsonPropertyName("projectId")] public string? ProjectId { get; init; }

    /// <summary>Project slug, when known.</summary>
    [JsonPropertyName("projectSlug")] public string? ProjectSlug { get; init; }

    /// <summary>Template slug, when known.</summary>
    [JsonPropertyName("templateSlug")] public string? TemplateSlug { get; init; }

    /// <summary>
    /// Name of the environment the document was rendered in, e.g. <c>sandbox</c> or <c>live</c>.
    /// Any name the API returns is passed through unchanged.
    /// </summary>
    [JsonPropertyName("environment")] public required string Environment { get; init; }

    /// <summary>Server timestamp when the document was rendered.</summary>
    [JsonPropertyName("createdAt")] public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>Number of pages in the document.</summary>
    [JsonPropertyName("pageCount")] public required int PageCount { get; init; }

    /// <summary>Size of the PDF in bytes.</summary>
    [JsonPropertyName("sizeBytes")] public required long SizeBytes { get; init; }

    /// <summary>Page format used (e.g. <c>A4</c>).</summary>
    [JsonPropertyName("format")] public required string Format { get; init; }

    /// <summary>
    /// State of the document: <c>available</c>, <c>deleted</c> or <c>expired</c> today. The set
    /// is open: a value this SDK does not know is returned unchanged.
    /// </summary>
    [JsonPropertyName("state")] public required string State { get; init; }
}
