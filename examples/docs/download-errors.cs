using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

var input = new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new Dictionary<string, object> { { "invoiceNumber", "INV-001" } },
};

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(60));

try
{
    byte[] pdf = await client.Render.PdfAsync(input, cancellationToken: cts.Token);
}
catch (PoliPageException ex) when (ex.Code == PoliPageErrorCode.Aborted)
{
    // Caller cancellation — never retried.
}
catch (PoliPageDownloadException)
{
    // The presigned PDF download failed (timeout, network or storage status).
}
catch (PoliPageException ex) when (ex.Code == PoliPageErrorCode.Timeout)
{
    // An API call timed out after its retries.
}
