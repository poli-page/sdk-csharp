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

try
{
    byte[] pdf = await client.Render.PdfAsync(input);
}
catch (PoliPageException ex) when (ex.Code == PoliPageErrorCode.QuotaExceeded)
{
    // Not retried by the SDK: the quota lasts until the monthly reset.
}
