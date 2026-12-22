// Demonstrates: client.Auth.WhoAmIAsync() — reads the identity of the client's API
// key: its type, its environment and its organization.
using PoliPage;

var client = new PoliPageClient(new PoliPageClientOptions
{
    ApiKey = Environment.GetEnvironmentVariable("POLI_PAGE_API_KEY")!,
});

Identity identity = await client.Auth.WhoAmIAsync();

Console.WriteLine($"{identity.Auth.KeyType} key for {identity.Auth.Environment}, organization {identity.Org?.Name}");
