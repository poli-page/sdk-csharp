using Microsoft.Extensions.Logging;
using PoliPage;

using var loggerFactory = LoggerFactory.Create(b => b.AddConsole());

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
    Logger = loggerFactory.CreateLogger<PoliPageClient>(),
});
