using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

var input = new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new { invoiceNumber = "INV-001" },
};

try
{
    var pdf = await client.Render.PdfAsync(input);
}
catch (PoliPageAuthException ex)       { Console.Error.WriteLine($"Check the API key: {ex.Message}"); }
catch (PoliPageRateLimitException ex)  { Console.Error.WriteLine($"Retry after {ex.RetryAfter}"); }
catch (PoliPageNotFoundException ex)   { Console.Error.WriteLine($"Not found: {ex.Message}"); }
catch (PoliPageValidationException ex) { Console.Error.WriteLine($"Bad input: {ex.Message}"); }
catch (PoliPageException ex)
{
    Console.Error.WriteLine($"Poli Page error: code={ex.Code} status={ex.StatusCode} requestId={ex.RequestId}");
    throw;
}
