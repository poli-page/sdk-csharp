using System.Globalization;

namespace PoliPage.Internal;

/// <summary>Reads the answer of a preview route: the HTML body and its page count header.</summary>
internal static class HtmlPreviewReader
{
    internal static async Task<DocumentPreviewResult> ReadAsync(HttpResponseMessage response)
    {
        // The transport already read the body into memory: no I/O, nothing to cancel.
        var html = await response.Content.ReadAsStringAsync(CancellationToken.None).ConfigureAwait(false);
        return new DocumentPreviewResult { Html = html, PageCount = ParsePageCount(response) };
    }

    private static int ParsePageCount(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("X-Document-Page-Count", out var values))
        {
            var raw = values.FirstOrDefault();
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
                return n;
        }
        return 0;
    }
}
