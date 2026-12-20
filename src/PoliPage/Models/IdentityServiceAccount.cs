using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>The service account a service key belongs to.</summary>
public sealed record IdentityServiceAccount
{
    /// <summary>Service account identifier.</summary>
    [JsonPropertyName("id")] public required string Id { get; init; }

    /// <summary>Service account name.</summary>
    [JsonPropertyName("name")] public required string Name { get; init; }
}
