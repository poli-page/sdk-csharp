using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>The proof of a document's generation, as Poli Page recorded and signed it.</summary>
/// <remarks>
/// Only the fields below are kept: a field a later API adds is dropped here, but the
/// <see cref="DocumentProofResult.Jws"/> still holds it.
/// </remarks>
public sealed record DocumentProof
{
    /// <summary>Issuer of the proof.</summary>
    [JsonPropertyName("iss")] public required string Iss { get; init; }

    /// <summary>Issue time, in seconds since the Unix epoch.</summary>
    [JsonPropertyName("iat")] public required long Iat { get; init; }

    /// <summary>
    /// Kind of proof, <c>poli-page.document-proof</c> today. Returned unchanged, whatever the
    /// value.
    /// </summary>
    [JsonPropertyName("type")] public required string Type { get; init; }

    /// <summary>
    /// Version of the payload layout, <c>1</c> today. Returned unchanged, whatever the value.
    /// </summary>
    [JsonPropertyName("version")] public required int Version { get; init; }

    /// <summary>The document the proof is about.</summary>
    [JsonPropertyName("document")] public required DocumentProofDocument Document { get; init; }

    /// <summary>The recorded hashes.</summary>
    [JsonPropertyName("hashes")] public required DocumentProofHashes Hashes { get; init; }

    /// <summary>Version of the rendering engine; <see langword="null"/> when it was not recorded.</summary>
    [JsonPropertyName("engineVersion")] public string? EngineVersion { get; init; }
}
