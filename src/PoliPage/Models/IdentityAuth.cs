using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>How a call is authenticated and what it may reach.</summary>
public sealed record IdentityAuth
{
    /// <summary>The authentication mode: <c>api-key</c> or <c>session</c>.</summary>
    [JsonPropertyName("mode")] public required string Mode { get; init; }

    /// <summary>The key type, <c>standard</c> or <c>service</c>; <see langword="null"/> when not a key.</summary>
    [JsonPropertyName("keyType")] public string? KeyType { get; init; }

    /// <summary>The environment the key is bound to (e.g. <c>sandbox</c>), when it is.</summary>
    [JsonPropertyName("environment")] public string? Environment { get; init; }

    /// <summary>The role, <c>owner</c>, <c>admin</c> or <c>developer</c>; <see langword="null"/> for a key.</summary>
    [JsonPropertyName("role")] public string? Role { get; init; }

    /// <summary>When the key expires; <see langword="null"/> when it does not. The API's own text, unchanged.</summary>
    [JsonPropertyName("expiresAt")] public string? ExpiresAt { get; init; }

    /// <summary>The slugs of the projects the key is limited to; <see langword="null"/> for all projects.</summary>
    [JsonPropertyName("projects")] public IReadOnlyList<string>? Projects { get; init; }

    /// <summary>The service account the key belongs to, when it is a service key.</summary>
    [JsonPropertyName("serviceAccount")] public IdentityServiceAccount? ServiceAccount { get; init; }
}
