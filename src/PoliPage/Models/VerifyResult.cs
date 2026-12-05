using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>
/// The answer of the verify calls: the documents of the key's organisation, environment and
/// project scope whose PDF has the hash, newest first. No match is an empty list.
/// </summary>
public sealed record VerifyResult
{
    /// <summary>The matching documents, newest first; empty when none matches.</summary>
    [JsonPropertyName("matches")] public required IReadOnlyList<IntegrityMatch> Matches { get; init; }
}
