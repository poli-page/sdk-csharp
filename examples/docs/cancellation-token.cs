using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

try
{
    byte[] pdf = await client.Render.PdfAsync(
        new RenderInput
        {
            Project  = "billing",
            Template = "invoice",
            Data     = new Dictionary<string, object> { { "invoiceNumber", "INV-001" } },
        },
        cancellationToken: cts.Token);
}
catch (PoliPageException ex) when (ex.Code == PoliPageErrorCode.Aborted)
{
    Console.WriteLine("cancelled by caller");
}
