using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>The organisation a key belongs to.</summary>
public sealed record IdentityOrg
{
    /// <summary>Organisation identifier.</summary>
    [JsonPropertyName("id")] public required string Id { get; init; }

    /// <summary>Organisation slug.</summary>
    [JsonPropertyName("slug")] public required string Slug { get; init; }

    /// <summary>Organisation name.</summary>
    [JsonPropertyName("name")] public required string Name { get; init; }

    /// <summary>The organisation's plan tier, as the API names it.</summary>
    [JsonPropertyName("tier")] public required string Tier { get; init; }

    /// <summary>The organisation's lifecycle status (e.g. <c>active</c>), as the API names it.</summary>
    [JsonPropertyName("lifecycleStatus")] public required string LifecycleStatus { get; init; }
}
