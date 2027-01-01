using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>
/// Something a render did without failing it: a clipped element, a missing asset, a dropped
/// font, a missing character, or an ignored attribute or style.
/// Listed in <see cref="DocumentDescriptor.Diagnostics"/>.
/// </summary>
public sealed record Diagnostic
{
    /// <summary>
    /// What happened, e.g. <c>clipped</c>, <c>missing-asset</c>, <c>dropped-font</c>,
    /// <c>missing-character</c>, <c>ignored-attribute</c> or <c>ignored-style</c>. An open set: any value
    /// the API returns is passed through unchanged.
    /// </summary>
    [JsonPropertyName("kind")] public required string Kind { get; init; }

    /// <summary>The API's description of what happened.</summary>
    [JsonPropertyName("message")] public required string Message { get; init; }

    /// <summary>The element concerned, sent for <c>clipped</c>; <see langword="null"/> when not sent.</summary>
    [JsonPropertyName("elementId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ElementId { get; init; }

    /// <summary>
    /// The path concerned, sent for <c>missing-asset</c> and <c>dropped-font</c>;
    /// <see langword="null"/> when not sent.
    /// </summary>
    [JsonPropertyName("path")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Path { get; init; }
}
