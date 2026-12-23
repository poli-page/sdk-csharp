using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

// The proof of a document's generation, and the same payload signed by Poli Page
DocumentProofResult result = await client.Documents.ProofAsync("doc_abc123");
Console.WriteLine(result.Proof.Hashes.PdfSha256);
Console.WriteLine(result.Jws); // compact JWS (ES256)

// Which documents of yours produced this PDF? The file is hashed locally and never uploaded.
VerifyResult found = await client.Documents.VerifyFileAsync("invoice.pdf");
foreach (IntegrityMatch match in found.Matches)
    Console.WriteLine($"{match.DocumentId} ({match.State})");
