using System.Text.Json.Serialization;

namespace PoliPage;

/// <summary>
/// Who the API key is: how it authenticates, the key itself and its organisation. The answer of
/// <see cref="Auth.WhoAmIAsync"/>.
/// </summary>
public sealed record Identity
{
    /// <summary>How the call is authenticated and what it may reach.</summary>
    [JsonPropertyName("auth")] public required IdentityAuth Auth { get; init; }

    /// <summary>The API key that made the call; <see langword="null"/> when no key did.</summary>
    [JsonPropertyName("key")] public IdentityKey? Key { get; init; }

    /// <summary>The organisation the key belongs to; <see langword="null"/> when there is none.</summary>
    [JsonPropertyName("org")] public IdentityOrg? Org { get; init; }
}
