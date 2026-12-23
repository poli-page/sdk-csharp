using Microsoft.Extensions.Logging;
using PoliPage;

var loggerFactory = LoggerFactory.Create(b => b.AddConsole());

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey         = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
    RequestTimeout = TimeSpan.FromSeconds(30),
    MaxRetries     = 3,
    RetryDelay     = TimeSpan.FromMilliseconds(250),
    Logger         = loggerFactory.CreateLogger<PoliPageClient>(),
    OnRetry        = evt => Console.WriteLine($"retry attempt={evt.Attempt} delay={evt.Delay}"),
    OnError        = ex  => Console.Error.WriteLine($"terminal failure: {ex.Message}"),
});
