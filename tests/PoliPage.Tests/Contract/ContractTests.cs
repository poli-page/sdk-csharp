using System.Collections.Concurrent;
using Xunit;
using Xunit.Abstractions;
using Xunit.Sdk;

namespace PoliPage.Tests.Contract;

// Conformance with the Poli Page API contract (https://github.com/poli-page/api-contract).
//
// CI downloads contract.json from the commit api-contract.pin names and sets POLI_CONTRACT to
// its path; without it the suite fails. Every `kind: "sdk"` case runs against a local HTTP
// server (MockServer) that answers the case's responses in order and records each request; the
// test then compares the recorded requests, the OnRequest / OnRetry events and the
// normalized result with the case's `expect` (ContractCaseRunner). Each case runs twice:
// with the HttpClients the SDK creates, and with one injected HttpClient. The last test
// fails unless every case passed both ways, so none can drop out of a green run.
//
// Locally: `POLI_CONTRACT=/path/to/contract.json dotnet test`.

/// <summary>Runs <see cref="ContractTests.Every_sdk_case_passed"/> after the cases it counts.</summary>
public sealed class EveryCasePassedLast : ITestCaseOrderer
{
    public IEnumerable<TTestCase> OrderTestCases<TTestCase>(IEnumerable<TTestCase> testCases)
        where TTestCase : ITestCase
        => testCases.OrderBy(t => t.TestMethod.Method.Name == nameof(ContractTests.Every_sdk_case_passed));
}

/// <summary>
/// The cases keep the contract's attempt timeouts, mostly 1 s, which a small runner can miss
/// while other tests take its threads: they run alone.
/// </summary>
[CollectionDefinition(nameof(ContractTests), DisableParallelization = true)]
public sealed class ContractRunsAlone;

[Collection(nameof(ContractTests))]
[TestCaseOrderer("PoliPage.Tests.Contract.EveryCasePassedLast", "PoliPage.Tests")]
public sealed class ContractTests
{
    /// <summary>The row of a contract that cannot be run, so the failure shows.</summary>
    private const string Unavailable = "(contract unavailable)";

    private static readonly ConcurrentDictionary<(ClientTransport, string), bool> Passed = new();

    /// <summary>One row per case id this SDK runs, in contract order.</summary>
    public static TheoryData<string> Cases
    {
        get
        {
            var contract = ContractFile.Current;
            var data = new TheoryData<string>();
            if (contract.UnavailableReason is not null || contract.RunnableIds.Count == 0)
            {
                data.Add(Unavailable);
                return data;
            }

            foreach (var id in contract.RunnableIds)
                data.Add(id);
            return data;
        }
    }

    [Fact]
    public void Contract_is_valid()
    {
        var problems = ContractFile.Current.Problems;
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public Task Case(string id) => RunAsync(id, ClientTransport.SdkOwned);

    [Theory]
    [MemberData(nameof(Cases))]
    public Task Case_through_injected_HttpClient(string id) => RunAsync(id, ClientTransport.Injected);

    [Fact]
    public void Every_sdk_case_passed()
    {
        var ids = ContractFile.Current.RunnableIds;
        Assert.NotEmpty(ids);
        var missing = (
            from transport in Enum.GetValues<ClientTransport>()
            from id in ids
            where !Passed.ContainsKey((transport, id))
            select $"{id} ({transport})").ToList();
        Assert.True(missing.Count == 0, $"cases that did not pass:\n{string.Join("\n", missing)}");
    }

    private static async Task RunAsync(string id, ClientTransport transport)
    {
        var contract = ContractFile.Current;
        if (contract.UnavailableReason is { } reason)
            Assert.Fail(reason);
        Assert.True(contract.SdkCases.TryGetValue(id, out var testCase), $"the contract has no case {id}");

        var problems = await ContractCaseRunner.RunAsync(testCase, transport);
        var title = testCase["title"]?.GetValue<string>() ?? id;
        Assert.True(problems.Count == 0, $"{title}\n{string.Join("\n", problems)}");
        Passed.TryAdd((transport, id), true);
    }
}
