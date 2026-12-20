namespace PoliPage;

/// <summary>
/// HTML preview returned by <c>Documents.PreviewAsync</c> (a stored document) and
/// <c>Render.PreviewAsync</c> (a template rendered without storing a document).
/// </summary>
/// <remarks>
/// Carries the HTML of a rendered document as a single string plus the
/// page count from the <c>X-Document-Page-Count</c> response header: the
/// endpoint serves the HTML directly rather than a JSON envelope.
/// </remarks>
public sealed record DocumentPreviewResult
{
    /// <summary>The full HTML preview of the stored document.</summary>
    public required string Html { get; init; }

    /// <summary>Page count parsed from the <c>X-Document-Page-Count</c> response header.</summary>
    public required int PageCount { get; init; }
}
