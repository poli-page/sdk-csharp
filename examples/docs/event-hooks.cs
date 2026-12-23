using System.Diagnostics.Metrics;
using PoliPage;

using var meter = new Meter("billing");
var retries = meter.CreateCounter<int>("poli.retry");

var options = new PoliPageClientOptions
{
    ApiKey  = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
    OnRetry = evt   => retries.Add(1, new KeyValuePair<string, object?>("attempt", evt.Attempt)),
    OnError = error => Console.Error.WriteLine(error),
};
var client = new PoliPageClient(options);
