using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using PoliPage.Internal;

namespace PoliPage;

/// <summary>
/// Manages stored documents on Poli Page's CDN: retrieve metadata, regenerate
/// presigned URLs, fetch HTML previews and thumbnails, soft-delete documents.
/// Accessed via <see cref="PoliPageClient.Documents"/>.
/// </summary>
public sealed class Documents
{
    private readonly ITransport _transport;
    private readonly Func<string, CancellationToken, Task<byte[]>> _downloader;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new System.Text.Json.Serialization.JsonStringEnumConverter<Orientation>(JsonNamingPolicy.CamelCase),
            new System.Text.Json.Serialization.JsonStringEnumConverter<PageFormat>(),
        },
    };

    internal Documents(ITransport transport, Func<string, CancellationToken, Task<byte[]>> downloader)
    {
        _transport = transport;
        _downloader = downloader;
    }

    /// <summary>
    /// Retrieves the descriptor for a stored document, refreshing the presigned
    /// PDF URL. Use this when the original URL has expired (~15 min TTL).
    /// </summary>
    /// <param name="documentId">The server-issued document identifier (e.g. <c>doc_…</c>).</param>
    /// <param name="options">Optional per-call overrides (timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A fresh <see cref="DocumentDescriptor"/> with a new presigned URL.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="documentId"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageNotFoundException">The document does not exist.</exception>
    /// <exception cref="PoliPageGoneException">The document was soft-deleted.</exception>
    /// <exception cref="PoliPageInvalidResponseException">The API answered a 2xx whose body is not JSON.</exception>
    /// <exception cref="PoliPageException">Any other API failure.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<DocumentDescriptor> GetAsync(
        string documentId,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Only null is refused: any other id, even empty, is URL-encoded into the path and
        // the API answers it (an empty id reaches no route: 404 NOT_FOUND).
        ArgumentNullException.ThrowIfNull(documentId);

        var path = $"/v1/documents/{Uri.EscapeDataString(documentId)}";

        using var response = await _transport.GetAsync(
            path,
            options,
            "application/json",
            expectsJson: true,
            cancellationToken).ConfigureAwait(false);

        var json = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
#pragma warning disable IL2026, IL3050
        var descriptor = JsonSerializer.Deserialize<DocumentDescriptor>(json, JsonOptions);
#pragma warning restore IL2026, IL3050
        return (descriptor ?? throw new PoliPageException(
                PoliPageErrorCode.Unknown,
                (int)response.StatusCode,
                "Documents.GetAsync: server returned 2xx with no JSON body."))
            with
        { Downloader = _downloader };
    }

    /// <summary>
    /// Soft-deletes a stored document. The presigned URL is invalidated and
    /// subsequent <see cref="GetAsync"/> calls return <c>410 DOCUMENT_GONE</c>. The bytes are
    /// preserved on the CDN for the organisation's retention window. Idempotent: deleting
    /// an already-deleted document also resolves (the API answers <c>204</c>).
    /// </summary>
    /// <param name="documentId">The server-issued document identifier (e.g. <c>doc_…</c>).</param>
    /// <param name="options">Optional per-call overrides (timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="documentId"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageNotFoundException">The document does not exist.</exception>
    /// <exception cref="PoliPageException">Any other API failure.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task DeleteAsync(
        string documentId,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Only null is refused: any other id, even empty, is URL-encoded into the path and
        // the API answers it (an empty id reaches no route: 404 NOT_FOUND).
        ArgumentNullException.ThrowIfNull(documentId);

        var path = $"/v1/documents/{Uri.EscapeDataString(documentId)}";

        using var response = await _transport.DeleteAsync(path, options, cancellationToken).ConfigureAwait(false);
        // SendAndMapErrorsAsync already throws on non-2xx; nothing more to do here.
        // The response body (if any) is discarded — the contract is "did it delete or not".
    }

    /// <summary>
    /// Fetches an HTML preview of a stored document plus the page count from the
    /// <c>X-Document-Page-Count</c> response header.
    /// </summary>
    /// <param name="documentId">The server-issued document identifier (e.g. <c>doc_…</c>).</param>
    /// <param name="options">Optional per-call overrides (timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A <see cref="DocumentPreviewResult"/> with the full HTML body and page count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="documentId"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageNotFoundException">The document does not exist.</exception>
    /// <exception cref="PoliPageGoneException">The document was soft-deleted.</exception>
    /// <exception cref="PoliPageException">Any other API failure.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<DocumentPreviewResult> PreviewAsync(
        string documentId,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Only null is refused: any other id, even empty, is URL-encoded into the path and
        // the API answers it (an empty id reaches no route: 404 NOT_FOUND).
        ArgumentNullException.ThrowIfNull(documentId);

        var path = $"/v1/documents/{Uri.EscapeDataString(documentId)}/preview";

        using var response = await _transport.GetAsync(
            path,
            options,
            "text/html",
            expectsJson: false,
            cancellationToken).ConfigureAwait(false);

        var html = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
        var pageCount = ParseDocumentPageCount(response);

        return new DocumentPreviewResult
        {
            Html = html,
            PageCount = pageCount,
        };
    }

    /// <summary>
    /// Renders thumbnail images for each page of a stored document.
    /// </summary>
    /// <param name="documentId">The server-issued document identifier (e.g. <c>doc_…</c>).</param>
    /// <param name="thumbnailOptions">
    /// Optional width, format, quality and pages. <see langword="null"/>, or options with
    /// nothing set, sends <c>{}</c> so every API default applies.
    /// </param>
    /// <param name="options">Optional per-call overrides (timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>One <see cref="Thumbnail"/> per page of the source document.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="documentId"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageNotFoundException">The document does not exist.</exception>
    /// <exception cref="PoliPageInvalidResponseException">The API answered a 2xx whose body is not JSON.</exception>
    /// <exception cref="PoliPageException">Any other API failure.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<IReadOnlyList<Thumbnail>> ThumbnailsAsync(
        string documentId,
        ThumbnailOptions? thumbnailOptions = null,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Only null is refused: any other id, even empty, is URL-encoded into the path and
        // the API answers it (an empty id reaches no route: 404 NOT_FOUND).
        ArgumentNullException.ThrowIfNull(documentId);

        var path = $"/v1/documents/{Uri.EscapeDataString(documentId)}/thumbnails";
        var idempotencyKey = options?.IdempotencyKey ?? Guid.NewGuid().ToString();

        // Why: the deployed API expects { "thumbnails": { ... } } so the server can extend the
        // envelope with non-option fields later (e.g. signed timestamps) without breaking clients.
        // With no option set the body is {} and every API default applies.
        using var response = await _transport.PostAsync(
            path,
            new ThumbnailsRequest(HasAnyOption(thumbnailOptions) ? thumbnailOptions : null),
            idempotencyKey,
            options,
            "application/json",
            cancellationToken).ConfigureAwait(false);

        var json = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
#pragma warning disable IL2026, IL3050
        var envelope = JsonSerializer.Deserialize<ThumbnailsEnvelope>(json, JsonOptions);
#pragma warning restore IL2026, IL3050
        return envelope?.Thumbnails ?? Array.Empty<Thumbnail>();
    }

    /// <summary>
    /// Retrieves the proof of a document's generation, the recorded hashes and the same
    /// payload signed by Poli Page. Unlike the other document calls it also answers for a
    /// deleted or expired document: <c>Proof.Document.State</c> is <c>available</c>,
    /// <c>deleted</c> or <c>expired</c>.
    /// </summary>
    /// <remarks>
    /// The SDK does not verify the signature and makes no JWKS call. To verify it offline,
    /// fetch <c>GET /.well-known/jwks.json</c> and use a JOSE library on
    /// <see cref="DocumentProofResult.Jws"/> (ES256). <c>Proof.Hashes.DataSha256</c> is the hash
    /// of the render's <c>data</c> in canonical form; the SDK has no helper to recompute it.
    /// </remarks>
    /// <param name="documentId">The server-issued document identifier (e.g. <c>doc_…</c>).</param>
    /// <param name="options">Optional per-call overrides (timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The proof and its signed form.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="documentId"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageNotFoundException">
    /// The document does not exist (<c>DOCUMENT_NOT_FOUND</c>), or it has no recorded hash
    /// (<c>PROOF_NOT_AVAILABLE</c>).
    /// </exception>
    /// <exception cref="PoliPageInvalidResponseException">The API answered a 2xx whose body is not JSON.</exception>
    /// <exception cref="PoliPageException">
    /// Any other API failure, such as <c>503 PROOF_SIGNING_UNAVAILABLE</c> (retried like any 5xx).
    /// </exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<DocumentProofResult> ProofAsync(
        string documentId,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Only null is refused: any other id, even empty, is URL-encoded into the path and
        // the API answers it (an empty id reaches no route: 404 NOT_FOUND).
        ArgumentNullException.ThrowIfNull(documentId);

        var path = $"/v1/documents/{Uri.EscapeDataString(documentId)}/proof";

        using var response = await _transport.GetAsync(
            path,
            options,
            "application/json",
            expectsJson: true,
            cancellationToken).ConfigureAwait(false);

        var json = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
#pragma warning disable IL2026, IL3050
        var result = JsonSerializer.Deserialize<DocumentProofResult>(json, JsonOptions);
#pragma warning restore IL2026, IL3050
        return result ?? throw new PoliPageException(
            PoliPageErrorCode.Unknown,
            (int)response.StatusCode,
            "Documents.ProofAsync: server returned 2xx with no JSON body.");
    }

    /// <summary>
    /// Finds the documents whose PDF has this SHA-256, those of the key's organisation,
    /// environment and project scope, newest first. No match is an empty list, never an error.
    /// </summary>
    /// <remarks>
    /// The hash is sent as given: a value that is not 64 lowercase hexadecimal characters gets
    /// the API's <c>400 VALIDATION_ERROR</c>, which the SDK does not check first. To hash a
    /// local PDF, use <see cref="VerifyFileAsync"/> or <see cref="VerifyBytesAsync"/>.
    /// </remarks>
    /// <param name="sha256">SHA-256 of the PDF, 64 lowercase hexadecimal characters.</param>
    /// <param name="options">Optional per-call overrides (idempotency key, timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The matches, possibly none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="sha256"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageValidationException">The API refused the value (<c>VALIDATION_ERROR</c>).</exception>
    /// <exception cref="PoliPageInvalidResponseException">The API answered a 2xx whose body is not JSON.</exception>
    /// <exception cref="PoliPageException">Any other API failure.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<VerifyResult> VerifyAsync(
        string sha256,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Only null is refused: the API validates the value and answers 400 VALIDATION_ERROR.
        ArgumentNullException.ThrowIfNull(sha256);

        var idempotencyKey = options?.IdempotencyKey ?? Guid.NewGuid().ToString();

        using var response = await _transport.PostAsync(
            "/v1/integrity/verify",
            new VerifyRequest(sha256),
            idempotencyKey,
            options,
            "application/json",
            cancellationToken).ConfigureAwait(false);

        var json = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
#pragma warning disable IL2026, IL3050
        var result = JsonSerializer.Deserialize<VerifyResult>(json, JsonOptions);
#pragma warning restore IL2026, IL3050
        return result ?? throw new PoliPageException(
            PoliPageErrorCode.Unknown,
            (int)response.StatusCode,
            "Documents.VerifyAsync: server returned 2xx with no JSON body.");
    }

    /// <summary>
    /// Hashes <paramref name="bytes"/> with SHA-256, locally, and calls <see cref="VerifyAsync"/>
    /// with the hash. The bytes are never uploaded. Exactly the bytes of the memory given are
    /// hashed: a slice of a larger buffer is hashed alone.
    /// </summary>
    /// <param name="bytes">The PDF's bytes.</param>
    /// <param name="options">Optional per-call overrides (idempotency key, timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The matches, possibly none.</returns>
    /// <exception cref="PoliPageException">See <see cref="VerifyAsync"/> for the failures.</exception>
    public Task<VerifyResult> VerifyBytesAsync(
        ReadOnlyMemory<byte> bytes,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
        => VerifyAsync(HashHex(bytes.Span), options, cancellationToken);

    /// <summary>
    /// Hashes the file at <paramref name="path"/> with SHA-256, locally, and calls
    /// <see cref="VerifyAsync"/> with the hash. The file is read as a stream, in chunks, never
    /// whole into memory, and never uploaded.
    /// </summary>
    /// <remarks>
    /// Only a regular file is read (links are followed). A directory, a FIFO, a device or a
    /// socket is refused, judged from its attributes before anything opens it: a FIFO would
    /// block until a writer came, and no cancellation could end that wait. To hash a stream,
    /// read it and use <see cref="VerifyBytesAsync"/>.
    /// </remarks>
    /// <param name="path">Path of the PDF file.</param>
    /// <param name="options">Optional per-call overrides (idempotency key, timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The matches, possibly none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or whitespace.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.IoError</c> when the file cannot be read (missing, not a
    /// regular file, unreadable): the message is <c>Failed to read file: &lt;reason&gt;</c>, with
    /// the file system's own text, and the file system's exception is the
    /// <see cref="Exception.InnerException"/>. No request is sent. Never retried.
    /// </exception>
    /// <exception cref="PoliPageException">See <see cref="VerifyAsync"/> for the other failures.</exception>
    public async Task<VerifyResult> VerifyFileAsync(
        string path,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string hash;
        try
        {
            TargetFileCheck.EnsureRegularFile(path);
            var stream = new FileStream(path, new FileStreamOptions
            {
                Mode = FileMode.Open,
                Access = FileAccess.Read,
                Share = FileShare.Read,
                Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
            });
            await using (stream.ConfigureAwait(false))
            {
                var digest = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
                hash = ToHex(digest);
            }
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            throw SdkErrors.Aborted(ex);
        }
        catch (Exception ex) when (SdkErrors.IsFileSystemFailure(ex))
        {
            throw SdkErrors.IoReadError(ex);
        }

        return await VerifyAsync(hash, options, cancellationToken).ConfigureAwait(false);
    }

    private static string HashHex(ReadOnlySpan<byte> bytes) => ToHex(SHA256.HashData(bytes));

    // Convert.ToHexStringLower needs .NET 9; the SDK also targets net8.0.
    private static string ToHex(byte[] digest) => Convert.ToHexString(digest).ToLowerInvariant();

    private static bool HasAnyOption(ThumbnailOptions? o)
        => o is not null && (o.Width is not null || o.Format is not null || o.Quality is not null || o.Pages is not null);

    private static int ParseDocumentPageCount(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("X-Document-Page-Count", out var values))
        {
            var raw = values.FirstOrDefault();
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
                return n;
        }
        return 0;
    }

    // Wire envelope. Server wraps the array in { "thumbnails": [...] } so we can add
    // fields later (e.g. signed timestamps) without breaking clients.
    private sealed record ThumbnailsEnvelope
    {
        [System.Text.Json.Serialization.JsonPropertyName("thumbnails")]
        public IReadOnlyList<Thumbnail>? Thumbnails { get; init; }
    }

    // Wire body of POST /v1/integrity/verify.
    private sealed record VerifyRequest(
        [property: System.Text.Json.Serialization.JsonPropertyName("sha256")] string Sha256);

    // Wire request envelope. Server expects the options nested under "thumbnails" so the
    // wire shape can grow (e.g. signed timestamps) without breaking older clients. A null
    // Thumbnails is omitted by the transport serializer, leaving {}.
    private sealed record ThumbnailsRequest(
        [property: System.Text.Json.Serialization.JsonPropertyName("thumbnails")] ThumbnailOptions? Thumbnails);
}
