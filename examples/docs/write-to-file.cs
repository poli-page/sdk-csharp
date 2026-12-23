using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

await client.RenderToFileAsync(
    new RenderInput
    {
        Project  = "billing",
        Template = "invoice",
        Data     = new Dictionary<string, object> { { "invoiceNumber", "INV-001" } },
    },
    "./invoices/INV-001.pdf");
