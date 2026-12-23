using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

string[] invoiceNumbers = ["INV-001", "INV-002"];

var tasks = invoiceNumbers.Select(invoiceNumber =>
    client.Render.DocumentAsync(new RenderInput
    {
        Project  = "billing",
        Template = "invoice",
        Data     = new { invoiceNumber },
    }));

DocumentDescriptor[] results = await Task.WhenAll(tasks);
