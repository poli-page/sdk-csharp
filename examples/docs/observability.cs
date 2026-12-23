using Microsoft.Extensions.Logging;
using PoliPage;

using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey  = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
    Logger  = loggerFactory.CreateLogger<PoliPageClient>(),
    OnRetry = evt => Console.WriteLine($"retry #{evt.Attempt} after {evt.Delay}: {evt.Reason}"),
    OnError = ex  => Console.Error.WriteLine($"terminal failure: {ex.Message}"),
});

byte[] pdf = await client.Render.PdfAsync(new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new Dictionary<string, object> { { "invoiceNumber", "INV-001" } },
});
