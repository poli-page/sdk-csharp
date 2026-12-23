using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

try
{
    byte[] pdf = await client.Render.PdfAsync(new RenderInput
    {
        Project  = "billing",
        Template = "invoice",
        Data     = new Dictionary<string, object>
        {
            { "invoiceNumber", "INV-001" },
            { "total", 1280 },
        },
    });
}
catch (PoliPageException ex)
{
    Console.Error.WriteLine($"render failed: code={ex.Code} requestId={ex.RequestId}");
    throw;
}
