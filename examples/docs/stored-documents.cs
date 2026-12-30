using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

// 1. Render and store
var doc = await client.Render.DocumentAsync(new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new { invoiceNumber = "INV-001" },
    Metadata = new RenderMetadata { ["customerId"] = "cust_123" },
});

// 2. Persist the document ID (in your database; a file here)
await File.WriteAllTextAsync("INV-001.documentId", doc.DocumentId);

// 3. Later, fetch a fresh presigned URL + download
var fresh = await client.Documents.GetAsync(doc.DocumentId);
byte[] pdf = await fresh.DownloadPdfAsync();

// 4. Generate thumbnails (Starter+ tier)
IReadOnlyList<Thumbnail> thumbs = await client.Documents.ThumbnailsAsync(
    doc.DocumentId,
    new ThumbnailOptions { ShortSide = 320, Format = ThumbnailFormat.Png });

// 5. Soft-delete when done (idempotent: deleting again also succeeds)
await client.Documents.DeleteAsync(doc.DocumentId);
