using System.Text.Json;
using System.Text.Json.Nodes;

namespace PoliPage.Tests.Contract;

/// <summary>
/// The pinned API contract (<c>contract.json</c> of poli-page/api-contract), read from the
/// path in <c>POLI_CONTRACT</c>.
/// </summary>
internal sealed class ContractFile
{
    /// <summary>The contract.json layout this harness reads.</summary>
    public const int FormatVersion = 3;

    /// <summary>This SDK's name in <c>policy.cancellationSdks</c>.</summary>
    public const string SdkName = "csharp";

    /// <summary>The <c>policy.normalizations</c> this harness applies; each must still be listed.</summary>
    public static readonly IReadOnlyList<string> AppliedNormalizations =
    [
        "N-STATUS-NULL",
        "N-REQID-NULL",
        "N-BYTES",
        "N-DELETE-NULL",
        "N-THUMBS-ARRAY",
        "N-PREVIEW",
        "N-IDENTITY",
        "N-DESCRIPTOR",
        "N-PROOF",
        "N-VERIFY",
        "N-DURATION-MS",
    ];

    private static readonly Lazy<ContractFile> Shared = new(Load);

    private ContractFile(
        string? unavailableReason,
        IReadOnlyList<string> problems,
        IReadOnlyDictionary<string, JsonObject> sdkCases,
        IReadOnlyList<string> runnableIds)
    {
        UnavailableReason = unavailableReason;
        Problems = problems;
        SdkCases = sdkCases;
        RunnableIds = runnableIds;
    }

    public static ContractFile Current => Shared.Value;

    /// <summary>Set when the contract cannot be run: why.</summary>
    public string? UnavailableReason { get; }

    /// <summary>What is wrong with the contract file.</summary>
    public IReadOnlyList<string> Problems { get; }

    /// <summary>Every <c>kind: "sdk"</c> case, by id.</summary>
    public IReadOnlyDictionary<string, JsonObject> SdkCases { get; }

    /// <summary>The ids of the sdk cases this SDK runs, and must pass, in contract order.</summary>
    public IReadOnlyList<string> RunnableIds { get; }

    private static ContractFile Load()
    {
        var path = Environment.GetEnvironmentVariable("POLI_CONTRACT");
        if (string.IsNullOrEmpty(path))
        {
            return Unavailable(
                "POLI_CONTRACT is not set: set it to the path of the contract.json of the commit "
                + "api-contract.pin names (see CONTRIBUTING.md)");
        }

        JsonObject root;
        try
        {
            root = JsonNode.Parse(File.ReadAllText(path)) as JsonObject
                ?? throw new JsonException("not a JSON object");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return Unavailable($"cannot read the contract at {path}: {ex.Message}");
        }

        if (root["formatVersion"] is not JsonValue version || !version.TryGetValue<int>(out var format))
            return Unavailable($"{path} is not a contract.json: it has no formatVersion");
        if (format != FormatVersion)
        {
            return Unavailable(
                $"contract.json formatVersion {format} is not supported (this harness reads format {FormatVersion}): "
                + "update tests/PoliPage.Tests/Contract");
        }

        return FromContract(root);
    }

    private static ContractFile FromContract(JsonObject root)
    {
        var problems = new List<string>();
        var policy = root["policy"] as JsonObject;
        var cancellationSdks = new HashSet<string>(
            (policy?["cancellationSdks"] as JsonArray ?? []).Select(n => n?.GetValue<string>() ?? ""),
            StringComparer.Ordinal);
        var normalizations = new HashSet<string>(
            (policy?["normalizations"] as JsonArray ?? []).Select(n => n?.GetValue<string>() ?? ""),
            StringComparer.Ordinal);
        foreach (var id in AppliedNormalizations.Where(id => !normalizations.Contains(id)))
            problems.Add($"normalization {id} is applied here but no longer listed by the contract");
        foreach (var id in normalizations.Where(id => !AppliedNormalizations.Contains(id)))
            problems.Add($"the contract lists normalization {id}, which this harness does not apply: implement it");

        var sdkCases = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
        var runnable = new List<string>();
        var cases = root["cases"] as JsonArray ?? [];
        for (var i = 0; i < cases.Count; i++)
        {
            var item = cases[i] as JsonObject;
            var id = item?["id"]?.GetValue<string>();
            var kind = item?["kind"]?.GetValue<string>();
            switch (kind)
            {
                case "sdk" when id is not null:
                    if (!sdkCases.TryAdd(id, item!))
                        problems.Add($"case id {id} appears twice");
                    else if (Runs(item!, cancellationSdks))
                        runnable.Add(id);
                    break;
                case "impl":
                    // For integration libraries.
                    break;
                default:
                    problems.Add($"cases[{i}] ({id}) has kind \"{kind}\": this harness knows only \"sdk\" and \"impl\"");
                    break;
            }
        }

        if (sdkCases.Count == 0)
            problems.Add("the contract has no \"sdk\" case");

        return new ContractFile(null, problems, sdkCases, runnable);
    }

    /// <summary>
    /// Whether the contract leaves this case to this SDK. A case with a requirement unknown
    /// here is run, so that it fails.
    /// </summary>
    private static bool Runs(JsonObject testCase, HashSet<string> cancellationSdks)
        => testCase["requires"]?.GetValue<string>() switch
        {
            "cancellation" => cancellationSdks.Contains(SdkName),
            // For the SDKs that reject an empty project before any request; this one does not.
            "localProjectCheck" => false,
            _ => true,
        };

    private static ContractFile Unavailable(string reason)
        => new(
            reason,
            [reason],
            new Dictionary<string, JsonObject>(StringComparer.Ordinal),
            []);
}
