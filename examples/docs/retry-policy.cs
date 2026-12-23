using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey     = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
    MaxRetries = 4,
    RetryDelay = TimeSpan.FromMilliseconds(250),
    OnRetry    = evt => Console.WriteLine($"attempt {evt.Attempt} in {evt.Delay}: {evt.Reason}"),
});

byte[] pdf = await client.Render.PdfAsync(new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new Dictionary<string, object> { { "invoiceNumber", "INV-001" } },
});
