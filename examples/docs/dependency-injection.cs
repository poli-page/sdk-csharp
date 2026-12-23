using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PoliPage;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddPoliPage(options =>
{
    options.ApiKey = builder.Configuration["PoliPage:ApiKey"]!;
});
builder.Services.AddTransient<InvoiceService>();

using var host = builder.Build();

var invoices = host.Services.GetRequiredService<InvoiceService>();
byte[] pdf = await invoices.RenderAsync("INV-001", CancellationToken.None);

// Inject PoliPageClient anywhere
public class InvoiceService(PoliPageClient poliPage)
{
    public Task<byte[]> RenderAsync(string invoiceNumber, CancellationToken ct) =>
        poliPage.Render.PdfAsync(new RenderInput
        {
            Project  = "billing",
            Template = "invoice",
            Data     = new { invoiceNumber },
        }, cancellationToken: ct);
}
