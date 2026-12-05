using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>A document whose PDF has the hash passed to <see cref="Documents.VerifyAsync"/>.</summary>
public sealed record IntegrityMatch
{
    /// <summary>Document identifier.</summary>
    [JsonPropertyName("documentId")] public required string DocumentId { get; init; }

    /// <summary>Project slug; <see langword="null"/> once unknown.</summary>
    [JsonPropertyName("projectSlug")] public string? ProjectSlug { get; init; }

    /// <summary>Template slug; <see langword="null"/> once unknown.</summary>
    [JsonPropertyName("templateSlug")] public string? TemplateSlug { get; init; }

    /// <summary>
    /// Name of the environment the document was rendered in, e.g. <c>sandbox</c> or <c>live</c>.
    /// Any name the API returns is passed through unchanged.
    /// </summary>
    [JsonPropertyName("environment")] public required string Environment { get; init; }

    /// <summary>Server timestamp when the document was rendered.</summary>
    [JsonPropertyName("createdAt")] public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>
    /// State of the document: <c>available</c>, <c>deleted</c> or <c>expired</c> today. The set
    /// is open: a value this SDK does not know is returned unchanged.
    /// </summary>
    [JsonPropertyName("state")] public required string State { get; init; }
}
