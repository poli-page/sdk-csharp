using System.Text.Json;
using PoliPage.Internal;

namespace PoliPage;

/// <summary>
/// Asks the API who the client's key is. Accessed via <see cref="PoliPageClient.Auth"/>.
/// </summary>
public sealed class Auth
{
    private readonly ITransport _transport;

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    internal Auth(ITransport transport) => _transport = transport;

    /// <summary>
    /// Returns the identity of the client's API key: how it authenticates, the key and its
    /// organisation. Use it to check a key before a first render.
    /// </summary>
    /// <param name="options">Optional per-call overrides (timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The key's <see cref="Identity"/>.</returns>
    /// <exception cref="PoliPageAuthException">The API returned 401 or 403 (e.g. <see cref="PoliPageErrorCode.InvalidApiKey"/>, <see cref="PoliPageErrorCode.ApiKeyExpired"/>).</exception>
    /// <exception cref="PoliPageInvalidResponseException">The API answered a 2xx whose body is not JSON.</exception>
    /// <exception cref="PoliPageException">Any other API failure.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<Identity> WhoAmIAsync(
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        using var response = await _transport.GetAsync(
            "/v1/me",
            options,
            "application/json",
            expectsJson: true,
            cancellationToken).ConfigureAwait(false);

        var json = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
#pragma warning disable IL2026, IL3050
        var identity = JsonSerializer.Deserialize<Identity>(json, JsonOptions);
#pragma warning restore IL2026, IL3050
        return identity ?? throw new PoliPageException(
            PoliPageErrorCode.Unknown,
            (int)response.StatusCode,
            "Auth.WhoAmIAsync: server returned 2xx with no JSON body.");
    }
}
