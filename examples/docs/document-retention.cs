using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

DocumentDescriptor doc = await client.Render.DocumentAsync(new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new Dictionary<string, object> { { "invoiceNumber", "INV-001" } },
});

if (doc.Storage == "ephemeral")
{
    // Deleted at doc.DeleteAfter: keep a copy now.
    await File.WriteAllBytesAsync("INV-001.pdf", await doc.DownloadPdfAsync());
}
