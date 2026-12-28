using System.Diagnostics;
using PoliPage;

// Your own source: register it with AddSource("billing") on your TracerProviderBuilder.
using var activities = new ActivitySource("billing");

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey    = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
    OnRequest = evt => activities.StartActivity($"{evt.Method} Poli Page", ActivityKind.Client)
        ?.SetTag("url.full", evt.Url)
        .SetTag("poli.attempt", evt.Attempt),
    OnResponse = evt =>
    {
        // Stop the attempt's activity only: with no listener, Activity.Current is your own.
        if (Activity.Current is { } activity && activity.Source == activities)
        {
            activity.SetTag("http.response.status_code", evt.Status)
                .SetTag("poli.request_id", evt.RequestId)
                .Dispose();
        }
    },
    OnRetry = evt   => Console.WriteLine($"retry #{evt.Attempt} after {evt.Delay}: {evt.Reason}"),
    OnError = error => Console.Error.WriteLine(error),
});

byte[] pdf = await client.Render.PdfAsync(new RenderInput
{
    Project  = "billing",
    Template = "invoice",
    Data     = new { invoiceNumber = "INV-001" },
});
