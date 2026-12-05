using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>
/// The answer of <see cref="Documents.ProofAsync"/>: the proof and the same payload signed by
/// Poli Page.
/// </summary>
/// <remarks>
/// The SDK does not verify the signature. To verify it offline, fetch
/// <c>GET /.well-known/jwks.json</c> and use a JOSE library on <see cref="Jws"/> (ES256).
/// </remarks>
public sealed record DocumentProofResult
{
    /// <summary>The proof payload.</summary>
    [JsonPropertyName("proof")] public required DocumentProof Proof { get; init; }

    /// <summary>The same payload, signed by Poli Page, as a compact JWS (ES256).</summary>
    [JsonPropertyName("jws")] public required string Jws { get; init; }
}
