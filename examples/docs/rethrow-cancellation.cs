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

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));

byte[] pdf = await RenderAsync(cts.Token);

async Task<byte[]> RenderAsync(CancellationToken cancellationToken)
{
    try
    {
        return await client.Render.PdfAsync(input, cancellationToken: cancellationToken);
    }
    catch (PoliPageException ex) when (ex.Code == PoliPageErrorCode.Aborted)
    {
        // The task now ends Canceled, and ASP.NET Core sees a client abort.
        throw new OperationCanceledException(ex.Message, ex, cancellationToken);
    }
}
