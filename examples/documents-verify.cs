// Demonstrates: client.Documents.VerifyFileAsync(path) - hashes a PDF locally and finds
// the documents of your organization that produced it. VerifyBytesAsync(bytes) and
// VerifyAsync(sha256) work the same way. The file is never uploaded.
using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

VerifyResult result = await client.Documents.VerifyFileAsync("invoice.pdf");

if (result.Matches.Count == 0)
{
    Console.WriteLine("No document of yours produced this PDF.");
}

foreach (IntegrityMatch match in result.Matches)
{
    Console.WriteLine($"{match.DocumentId}: {match.TemplateSlug ?? "unknown template"} ({match.State}, {match.CreatedAt:u})");
}
