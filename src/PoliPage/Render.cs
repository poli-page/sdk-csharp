using System.Text.Json;
using PoliPage.Internal;

namespace PoliPage;

/// <summary>
/// Groups all render operations: PDF bytes, PDF stream, stored document, and HTML preview.
/// Accessed via <see cref="PoliPageClient.Render"/>.
/// </summary>
public sealed class Render
{
    private readonly ITransport _transport;
    private readonly Func<string, TimeSpan?, CancellationToken, Task<byte[]>> _downloader;
    private readonly Func<string, TimeSpan?, CancellationToken, Task<Stream>> _streamDownloader;
    private readonly Func<string, CancellationToken, Task<byte[]>> _descriptorDownloader;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters =
        {
            new System.Text.Json.Serialization.JsonStringEnumConverter<Orientation>(JsonNamingPolicy.CamelCase),
            new System.Text.Json.Serialization.JsonStringEnumConverter<PageFormat>(),
        },
    };

    internal Render(
        ITransport transport,
        Func<string, TimeSpan?, CancellationToken, Task<byte[]>> downloader,
        Func<string, TimeSpan?, CancellationToken, Task<Stream>> streamDownloader)
    {
        _transport = transport;
        _downloader = downloader;
        _streamDownloader = streamDownloader;
        // A descriptor's DownloadPdfAsync is bounded by the client's timeout.
        _descriptorDownloader = (url, cancellationToken) => downloader(url, null, cancellationToken);
    }

    /// <summary>
    /// Renders a stored project template to a PDF and returns the raw bytes.
    /// </summary>
    /// <remarks>
    /// Two HTTP requests: the render, then the download of the PDF from its presigned URL.
    /// The timeout (<see cref="RequestOptions.RequestTimeout"/>, else
    /// <see cref="PoliPageClientOptions.RequestTimeout"/>) bounds each API attempt and, once
    /// more, the whole download. The download is never retried.
    /// </remarks>
    /// <param name="input">The project, template and data to render.</param>
    /// <param name="options">Optional per-call overrides (idempotency key, timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The raw PDF bytes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="input"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageAuthException">The API returned 401 or 403.</exception>
    /// <exception cref="PoliPageNotFoundException">The API returned 404 (e.g. <see cref="PoliPageErrorCode.TemplateNotFound"/>, <see cref="PoliPageErrorCode.ProjectNotInEnvironment"/>).</exception>
    /// <exception cref="PoliPageValidationException">The API returned 400 or 422 (invalid input).</exception>
    /// <exception cref="PoliPageRateLimitException">The API returned 429; <see cref="PoliPageRateLimitException.RetryAfter"/> exposes the server's retry hint.</exception>
    /// <exception cref="PoliPageNetworkException">DNS, TCP, or TLS failure before the response was received.</exception>
    /// <exception cref="PoliPageInvalidResponseException">The API answered a 2xx whose body is not JSON.</exception>
    /// <exception cref="PoliPageDownloadException">
    /// The PDF download failed (<c>DOWNLOAD_FAILED</c>): a non-2xx storage status, no complete
    /// answer, or no whole PDF within the timeout (<c>Failed to download PDF: timeout</c>).
    /// </exception>
    /// <exception cref="PoliPageException">Any other API failure, or a per-request timeout (<see cref="PoliPageErrorCode.Timeout"/>).</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<byte[]> PdfAsync(
        RenderInput input,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        // The Poli Page API has a single render endpoint that always returns a stored
        // DocumentDescriptor with a presigned URL. Mirrors sdk-node's render.pdf (src/render.ts:78-114).
        var descriptor = await RenderDocumentCoreAsync(input, options, cancellationToken).ConfigureAwait(false);
        return await _downloader(descriptor.PresignedPdfUrl, options?.RequestTimeout, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Renders a stored project template to a PDF and returns a streaming
    /// <see cref="Stream"/> over the response body. The caller is responsible
    /// for disposing the returned stream, which releases the underlying
    /// HTTP response.
    /// </summary>
    /// <remarks>
    /// The timeout (<see cref="RequestOptions.RequestTimeout"/>, else
    /// <see cref="PoliPageClientOptions.RequestTimeout"/>) bounds each API attempt and, for the
    /// download, the wait for the storage's answer and each read of the stream: an idle
    /// timeout, not a total, so a large PDF read at the caller's pace is never cut off. Past
    /// it, the call, or the read, throws <see cref="PoliPageDownloadException"/> with the
    /// message <c>Failed to download PDF: timeout</c>.
    /// </remarks>
    /// <param name="input">The project, template and data to render.</param>
    /// <param name="options">Optional per-call overrides (idempotency key, timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>
    /// A read-only <see cref="Stream"/> that owns the underlying response. Disposing
    /// the stream releases the response and its socket. Use this overload for
    /// large PDFs where buffering the whole document into memory is wasteful.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="input"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageException">See <see cref="PdfAsync"/> for the full mapping.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<Stream> PdfStreamAsync(
        RenderInput input,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var descriptor = await RenderDocumentCoreAsync(input, options, cancellationToken).ConfigureAwait(false);
        return await _streamDownloader(descriptor.PresignedPdfUrl, options?.RequestTimeout, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Renders a project template and stores the result on Poli Page's CDN.
    /// Returns a <see cref="DocumentDescriptor"/> with a short-lived presigned URL.
    /// Use this when you want to defer the binary download (e.g. queue the URL
    /// for a worker) or fetch metadata without paying for the bytes.
    /// </summary>
    /// <param name="input">The project, template and data to render.</param>
    /// <param name="options">Optional per-call overrides (idempotency key, timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>
    /// A <see cref="DocumentDescriptor"/> with <see cref="DocumentDescriptor.PresignedPdfUrl"/>
    /// pointing at the stored document. Call <see cref="DocumentDescriptor.DownloadPdfAsync"/>
    /// to fetch the bytes via the SDK's header-less download transport.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="input"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageException">See <see cref="PdfAsync"/> for the full mapping.</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public Task<DocumentDescriptor> DocumentAsync(
        RenderInput input,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        return RenderDocumentCoreAsync(input, options, cancellationToken);
    }

    /// <summary>
    /// Renders a project template to HTML, without storing a document, and returns the HTML
    /// with its page count (the <c>X-Document-Page-Count</c> response header). Use it to show
    /// a template with its data before rendering a PDF.
    /// </summary>
    /// <param name="input">The project, template and data to preview.</param>
    /// <param name="options">Optional per-call overrides (idempotency key, timeout, extra headers).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A <see cref="DocumentPreviewResult"/> with the full HTML and the page count.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="input"/> is <see langword="null"/>.</exception>
    /// <exception cref="PoliPageException">See <see cref="PdfAsync"/> for the failure mapping (there is no download).</exception>
    /// <exception cref="PoliPageException">
    /// With <c>Code == PoliPageErrorCode.Aborted</c> when <paramref name="cancellationToken"/> was
    /// cancelled; the original <see cref="OperationCanceledException"/> is the
    /// <see cref="Exception.InnerException"/>.
    /// </exception>
    public async Task<DocumentPreviewResult> PreviewAsync(
        RenderInput input,
        RequestOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        var idempotencyKey = options?.IdempotencyKey ?? input.IdempotencyKey ?? Guid.NewGuid().ToString();

        using var response = await _transport.PostAsync(
            "/v1/preview",
            input,
            idempotencyKey,
            options,
            "text/html",
            expectsJson: false,
            cancellationToken).ConfigureAwait(false);

        return await HtmlPreviewReader.ReadAsync(response).ConfigureAwait(false);
    }

    // Shared core for PdfAsync, PdfStreamAsync, and DocumentAsync. Posts the render
    // request and parses the descriptor envelope. The Downloader closure is injected so
    // DocumentDescriptor.DownloadPdfAsync works on returned records (only callers that
    // expose the descriptor to the user need that — internal byte/stream consumers
    // call the closures directly).
    private async Task<DocumentDescriptor> RenderDocumentCoreAsync(
        RenderInput input,
        RequestOptions? options,
        CancellationToken cancellationToken)
    {
        // Precedence: per-call RequestOptions wins over input-level IdempotencyKey, both win over the auto-generated UUID.
        var idempotencyKey = options?.IdempotencyKey ?? input.IdempotencyKey ?? Guid.NewGuid().ToString();

        using var response = await _transport.PostAsync(
            "/v1/render",
            input,
            idempotencyKey,
            options,
            "application/json",
            expectsJson: true,
            cancellationToken).ConfigureAwait(false);

        var descriptor = await ParseDescriptorAsync(response).ConfigureAwait(false);
        return descriptor with { Downloader = _descriptorDownloader };
    }

    private static async Task<DocumentDescriptor> ParseDescriptorAsync(HttpResponseMessage response)
    {
        // The transport already read the body into memory and checked that it is JSON: no
        // I/O, nothing to cancel.
        var json = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
        // Why: Phase 8 will replace this with JsonSerializerContext (source-gen). Until then,
        // suppress IL2026/IL3050 — dynamic deserialization is only a concern for AOT-published
        // apps, not the JIT runtime the SDK currently targets.
#pragma warning disable IL2026, IL3050
        var descriptor = JsonSerializer.Deserialize<DocumentDescriptor>(json, JsonOptions);
#pragma warning restore IL2026, IL3050
        return descriptor
            ?? throw new PoliPageException(
                PoliPageErrorCode.Unknown,
                (int)response.StatusCode,
                "Render.DocumentAsync: server returned 2xx with no JSON body.");
    }
}
