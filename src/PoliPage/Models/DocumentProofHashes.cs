using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>The hashes Poli Page recorded when it generated a document.</summary>
public sealed record DocumentProofHashes
{
    /// <summary>SHA-256 of the PDF, 64 lowercase hexadecimal characters.</summary>
    [JsonPropertyName("pdfSha256")] public required string PdfSha256 { get; init; }

    /// <summary>
    /// Hash of the render's <c>data</c> in canonical form, when it was recorded; otherwise
    /// <see langword="null"/>.
    /// </summary>
    [JsonPropertyName("dataSha256")] public string? DataSha256 { get; init; }

    /// <summary>Hash of the template bundle, when it was recorded; otherwise <see langword="null"/>.</summary>
    [JsonPropertyName("bundleHash")] public string? BundleHash { get; init; }
}
