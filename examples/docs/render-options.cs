using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

byte[] invoicePdf = await client.Render.PdfAsync(new RenderInput
{
    Project     = "billing",
    Template    = "invoice",
    Data        = new Dictionary<string, object>
    {
        { "invoiceNumber", "INV-001" },
        { "total", 1280 },
    },
    Format      = PageFormat.A4,
    Orientation = Orientation.Portrait,
    Metadata    = new RenderMetadata { ["customerId"] = "cust_123" },
});
