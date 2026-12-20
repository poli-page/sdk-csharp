using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>The API key that made a call. The secret is never returned: only its prefix and a preview.</summary>
public sealed record IdentityKey
{
    /// <summary>Key identifier.</summary>
    [JsonPropertyName("id")] public required string Id { get; init; }

    /// <summary>The name given to the key.</summary>
    [JsonPropertyName("name")] public required string Name { get; init; }

    /// <summary>The key's prefix (e.g. <c>pp_sandbox_</c>).</summary>
    [JsonPropertyName("prefix")] public required string Prefix { get; init; }

    /// <summary>A masked form of the key, safe to display.</summary>
    [JsonPropertyName("preview")] public required string Preview { get; init; }

    /// <summary>When the key was created.</summary>
    [JsonPropertyName("createdAt")] public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the key was last used; <see langword="null"/> if never.</summary>
    [JsonPropertyName("lastUsedAt")] public DateTimeOffset? LastUsedAt { get; init; }
}
