// Demonstrates: client.Render.PreviewAsync(input) — renders a template to HTML
// without storing a document, and returns the HTML with its page count.
using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

DocumentPreviewResult preview = await client.Render.PreviewAsync(new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new Dictionary<string, object>
    {
        { "invoiceNumber", "INV-001" },
        { "total", 1280 },
    },
});

Console.WriteLine($"{preview.PageCount} page(s), {preview.Html.Length} characters of HTML");
