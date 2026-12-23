using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

try
{
    byte[] pdf = await client.Render.PdfAsync(
        new RenderInput
        {
            Project  = "billing",
            Template = "invoice",
            Data     = new Dictionary<string, object>
            {
                { "invoiceNumber", "INV-001" },
                { "total", 1280 },
            },
        },
        cancellationToken: cts.Token);
}
catch (PoliPageException ex) when (ex.Code == PoliPageErrorCode.Aborted)
{
    // Caller cancellation — never retried.
}
