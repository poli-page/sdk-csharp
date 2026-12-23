using PoliPage;

var handler = new TracingHandler { InnerHandler = new SocketsHttpHandler() };
var http    = new HttpClient(handler);

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey     = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
    HttpClient = http,
});

byte[] pdf = await client.Render.PdfAsync(new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new { invoiceNumber = "INV-001" },
});

public class TracingHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var response = await base.SendAsync(request, cancellationToken);
        Console.WriteLine($"{request.Method} {request.RequestUri} -> {(int)response.StatusCode}");
        return response;
    }
}
