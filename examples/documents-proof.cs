// Demonstrates: client.Documents.ProofAsync(id) - retrieves the proof of a document's
// generation and the same payload signed by Poli Page.
using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

DocumentProofResult result = await client.Documents.ProofAsync("doc_abc123");

Console.WriteLine($"{result.Proof.Document.Id} is {result.Proof.Document.State}");
Console.WriteLine($"PDF SHA-256: {result.Proof.Hashes.PdfSha256}");

// The JWS (ES256) is verified with a JOSE library against /.well-known/jwks.json;
// the SDK does not do it.
Console.WriteLine($"Signed proof: {result.Jws}");
