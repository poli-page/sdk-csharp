// Loads the built examples and reads the request off HttpClient's diagnostic event: reflection, never trimmed.
#pragma warning disable IL2026, IL2075

using System.Diagnostics;
using System.Reflection;
using FluentAssertions;
using PoliPage.Tests.Contract;
using Xunit;

namespace PoliPage.Tests;

/// <summary>
/// The examples set the environment, the current directory and where api.poli.page leads,
/// all process-wide: they run alone.
/// </summary>
[CollectionDefinition(nameof(DocsExamplesTests), DisableParallelization = true)]
public sealed class DocsExamplesRunAlone;

/// <summary>
/// Runs every program of <c>examples/</c>, as built by <c>Examples.csproj</c>, against the
/// contract's mock: each one, unchanged, calls api.poli.page, and its requests are answered
/// with the responses of the contract's <c>.ok</c> cases.
/// </summary>
[Collection(nameof(DocsExamplesTests))]
public sealed class DocsExamplesTests
{
    private const string Render = "POST /v1/render";
    // The id of the document in the contract's answers, and the one the examples type in.
    private const string StoredId = "7c2e9a41-5b3d-4f8e-a1c6-2d9b0e4f7a53";
    private const string Storage = $"GET /storage/{StoredId}.pdf";
    private const string Stored = "/v1/documents/" + StoredId;
    private const string Document = "/v1/documents/doc_abc123";

    /// <summary>The storage's answer alone, where no case gives it by itself.</summary>
    private const string Pdf = "pdf";

    // Example, the contract cases that answer it in order, the requests it must send.
    private static readonly (string Example, string[] Cases, string[] Requests)[] Rows =
    [
        ("auth-whoami", ["auth.whoami.ok"], ["GET /v1/me"]),
        ("documents-delete", ["documents.delete.ok"], ["DELETE " + Document]),
        ("documents-get", ["documents.get.ok"], ["GET " + Document]),
        ("documents-preview", ["documents.preview.ok"], [$"GET {Document}/preview"]),
        ("documents-proof", ["documents.proof.ok"], [$"GET {Document}/proof"]),
        ("documents-thumbnails", ["documents.thumbnails.ok"], [$"POST {Document}/thumbnails"]),
        ("documents-verify", ["documents.verify.ok"], ["POST /v1/integrity/verify"]),
        ("poli-page-client", [], []),
        ("render-document", ["render.pdf.ok"], [Render, Storage]),
        ("render-pdf-stream", ["render.pdf-stream.ok"], [Render, Storage]),
        ("render-pdf", ["render.pdf.ok"], [Render, Storage]),
        ("render-preview", ["render.preview.ok"], ["POST /v1/preview"]),
        ("render-to-file", ["render.pdf.ok"], [Render, Storage]),
        ("docs/activity", ["render.pdf.ok"], [Render, Storage]),
        ("docs/cancellation", ["render.pdf.ok"], [Render, Storage]),
        ("docs/cancellation-example", ["render.pdf.ok"], [Render, Storage]),
        ("docs/cancellation-token", ["render.pdf.ok"], [Render, Storage]),
        ("docs/client", [], []),
        ("docs/client-options", [], []),
        ("docs/configuration-overrides", ["render.pdf.ok"], [Render, Storage]),
        ("docs/dependency-injection", ["render.pdf.ok"], [Render, Storage]),
        ("docs/disable-retries", [], []),
        ("docs/document-integrity", ["documents.proof.ok", "documents.verify.ok"],
            [$"GET {Document}/proof", "POST /v1/integrity/verify"]),
        ("docs/document-retention", ["render.pdf.ok"], [Render, Storage]),
        ("docs/download-errors", ["render.pdf.ok"], [Render, Storage]),
        ("docs/error-handling", ["render.pdf.ok"], [Render, Storage]),
        ("docs/event-hooks", [], []),
        ("docs/first-render", ["render.pdf.ok"], [Render, Storage]),
        ("docs/idempotency-key", ["render.pdf.ok"], [Render, Storage]),
        ("docs/injected-http-client", [], []),
        ("docs/logging", ["render.pdf.ok"], [Render, Storage]),
        ("docs/observability", ["render.pdf.ok"], [Render, Storage]),
        ("docs/parallel-renders", ["render.document.ok", "render.document.ok"], [Render, Render]),
        ("docs/quick-start", ["render.pdf.ok"], [Render, Storage]),
        ("docs/quota-exceeded", ["render.pdf.ok"], [Render, Storage]),
        ("docs/render-errors", ["render.pdf.ok"], [Render, Storage]),
        ("docs/render-options", ["render.pdf.ok"], [Render, Storage]),
        ("docs/rethrow-cancellation", ["render.pdf.ok"], [Render, Storage]),
        ("docs/retry-policy", ["render.pdf.ok"], [Render, Storage]),
        ("docs/stored-documents",
            ["render.document.ok", "documents.get.ok", Pdf, "documents.thumbnails.ok", "documents.delete.ok"],
            [Render, "GET " + Stored, Storage, $"POST {Stored}/thumbnails", "DELETE " + Stored]),
        ("docs/tracing-handler", ["render.pdf.ok"], [Render, Storage]),
        ("docs/write-to-file", ["render.pdf.ok"], [Render, Storage]),
    ];

    public static TheoryData<string> Examples => new(Rows.Select(r => r.Example));

    [Fact]
    public void Every_example_file_has_a_row()
    {
        var examples = DocsPagesTests.Full("examples");
        var files = Directory.GetFiles(examples, "*.cs")
            .Concat(Directory.GetFiles(Path.Combine(examples, "docs"), "*.cs"))
            .Select(f => Path.GetRelativePath(examples, f).Replace('\\', '/')[..^3]);

        files.Should().BeEquivalentTo(Rows.Select(r => r.Example));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task Activity_example_stops_its_own_activity_and_never_the_callers(bool listening, int expected)
    {
        var stopped = new List<Activity>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => listening && source.Name == "billing",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = stopped.Add,
        };
        ActivitySource.AddActivityListener(listener);
        await using var server = new MockServer(origin => [.. Answers("render.pdf.ok", origin)]);
        using var caller = new Activity("caller").Start();

        await RunAsync("activity", new Uri(server.Origin));

        caller.IsStopped.Should().BeFalse();
        stopped.Select(a => (a.ParentId, a.GetTagItem("http.response.status_code")))
            .Should().Equal(Enumerable.Repeat((caller.Id, (object?)200), expected));
    }

    [Theory]
    [MemberData(nameof(Examples))]
    public async Task Example_runs_against_the_contract_mock(string example)
    {
        var (_, cases, requests) = Rows.Single(r => r.Example == example);
        // Checked here: the mock builds its answers while it serves, where a failure is lost.
        var contract = ContractFile.Current;
        if (cases.Length > 0)
            contract.UnavailableReason.Should().BeNull();
        cases.Where(id => id != Pdf).Should().BeSubsetOf(contract.SdkCases.Keys);
        await using var server = new MockServer(origin => [.. cases.SelectMany(id => Answers(id, origin))]);

        await RunAsync(Path.GetFileName(example), new Uri(server.Origin));

        var sent = server.Requests.Select(r => $"{r.Method} {r.Target.Split('?')[0]}").ToList();
        sent.Should().Equal(requests);
        server.Problems.Should().BeEmpty();
    }

    private static List<MockStep> Answers(string id, string origin)
    {
        if (id == Pdf)
            return [TransportTestSupport.Bytes(200, TransportTestSupport.Pdf, "application/pdf")];

        return ContractCaseRunner.BuildSteps(ContractFile.Current.SdkCases[id]["responses"]!.AsArray(), origin);
    }

    private static async Task RunAsync(string name, Uri mock)
    {
        var configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var assembly = Assembly.LoadFrom(DocsPagesTests.Full(
            $"examples/bin/{configuration}/{name}/net8.0/Example.{name}.dll"));

        var work = Directory.CreateTempSubdirectory("poli-example-");
        var previous = Directory.GetCurrentDirectory();
        Directory.SetCurrentDirectory(work.FullName);
        Environment.SetEnvironmentVariable("POLI_PAGE_API_KEY", TransportTestSupport.ApiKey);
        Environment.SetEnvironmentVariable("PoliPage__ApiKey", TransportTestSupport.ApiKey);
        await File.WriteAllBytesAsync("invoice.pdf", TransportTestSupport.Pdf);
        using var redirect = new ApiRedirect(mock);
        try
        {
            await Task.Run(() => assembly.EntryPoint!.Invoke(null, [Array.Empty<string>()]))
                .WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            Environment.SetEnvironmentVariable("POLI_PAGE_API_KEY", null);
            Environment.SetEnvironmentVariable("PoliPage__ApiKey", null);
            Directory.SetCurrentDirectory(previous);
            work.Delete(recursive: true);
        }
    }

    /// <summary>
    /// Sends the requests to api.poli.page to the mock instead: <see cref="HttpClient"/>
    /// announces each request on a <see cref="DiagnosticListener"/> before it connects.
    /// </summary>
    private sealed class ApiRedirect : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
    {
        private readonly Uri _mock;
        private readonly List<IDisposable> _subscriptions = [];
        private readonly IDisposable _all;

        public ApiRedirect(Uri mock)
        {
            _mock = mock;
            _all = DiagnosticListener.AllListeners.Subscribe(this);
        }

        public void OnNext(DiagnosticListener value)
        {
            if (value.Name == "HttpHandlerDiagnosticListener")
                _subscriptions.Add(value.Subscribe(this));
        }

        public void OnNext(KeyValuePair<string, object?> value)
        {
            if (value.Value?.GetType().GetProperty("Request")?.GetValue(value.Value) is HttpRequestMessage
                {
                    RequestUri.Host: "api.poli.page",
                } request)
            {
                request.RequestUri = new Uri(_mock, request.RequestUri.PathAndQuery);
            }
        }

        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void Dispose()
        {
            _all.Dispose();
            foreach (var subscription in _subscriptions)
                subscription.Dispose();
        }
    }
}
