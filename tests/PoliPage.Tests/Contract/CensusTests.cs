using System.Diagnostics;
using System.Text.Json.Nodes;
using Xunit;

namespace PoliPage.Tests.Contract;

// The census of the API contract (census/census.py of poli-page/api-contract) compares the
// public methods, params and error codes of this SDK, as surface.map lists them, with
// contract.json (POLI_CONTRACT), both ways. It is downloaded from the commit
// api-contract.pin names, so these tests need Python 3.9+ and the network.

/// <summary>census.py of the pinned commit, in a temporary virtual environment.</summary>
public sealed class CensusScript : IAsyncLifetime
{
    // One per test process: `dotnet test` runs the two target frameworks side by side.
    private readonly string _directory = Directory.CreateTempSubdirectory("poli-page-census-").FullName;

    private string Python => Path.Combine(
        _directory, "venv", OperatingSystem.IsWindows() ? @"Scripts\python.exe" : "bin/python");

    /// <summary>The Python of the machine, outside any virtual environment.</summary>
    internal static string SystemPython => OperatingSystem.IsWindows() ? "python" : "python3";

    /// <summary>A file of poli-page/api-contract, at the commit api-contract.pin names.</summary>
    internal static async Task<Uri> PinnedAsync(string file)
    {
        var pin = await File.ReadAllTextAsync(DocsPagesTests.Full("api-contract.pin"));
        return new Uri($"https://raw.githubusercontent.com/poli-page/api-contract/{pin.Split(' ')[0]}/{file}");
    }

    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "queries"));
        using var http = new HttpClient();
        foreach (var file in new[] { "census.py", "requirements.txt", "queries/csharp.scm" })
        {
            var content = await DownloadAsync(http, await PinnedAsync("census/" + file), TimeSpan.FromSeconds(2));
            await File.WriteAllBytesAsync(Path.Combine(_directory, file), content);
        }

        await SucceedAsync(SystemPython, "-I", "-m", "venv", "venv");
        await SucceedAsync(Python, "-I", "-m", "pip", "install", "--require-hashes", "-r", "requirements.txt");
    }

    public Task DisposeAsync()
    {
        Directory.Delete(_directory, recursive: true);
        return Task.CompletedTask;
    }

    /// <summary>Runs the census on the SDK whose root is <paramref name="repository"/>.</summary>
    public Task<(int ExitCode, string Output)> RunAsync(string repository)
        => StartAsync(repository, Python, "-I", Path.Combine(_directory, "census.py"));

    /// <summary>A download tried again three times, like the workflows' `curl --retry 3`.</summary>
    internal static async Task<byte[]> DownloadAsync(HttpClient http, Uri url, TimeSpan delay)
    {
        for (var retry = 0; ; retry++)
        {
            try
            {
                return await http.GetByteArrayAsync(url);
            }
            catch (Exception ex) when (retry < 3 && ex is HttpRequestException or TaskCanceledException)
            {
                await Task.Delay(delay);
            }
        }
    }

    private async Task SucceedAsync(string program, params string[] arguments)
    {
        var (exitCode, output) = await StartAsync(_directory, program, arguments);
        Assert.True(exitCode == 0, $"{program} {string.Join(' ', arguments)}\n{output}");
    }

    private static Task<(int ExitCode, string Output)> StartAsync(
        string workingDirectory, string program, params string[] arguments)
        => StartAsync(new ProcessStartInfo(program, arguments) { WorkingDirectory = workingDirectory });

    /// <summary>Runs a process to its end; its output, then its errors, in one text.</summary>
    internal static async Task<(int ExitCode, string Output)> StartAsync(ProcessStartInfo start)
    {
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, (await output + await errors).ReplaceLineEndings("\n").TrimEnd('\n'));
    }
}

public sealed class CensusDownloadTests
{
    [Theory]
    [InlineData(3, true)]
    [InlineData(4, false)]
    public async Task A_census_download_is_retried_three_times(int failures, bool succeeds)
    {
        using var handler = new FailingFirst(failures);
        using var http = new HttpClient(handler);

        var download = () => CensusScript.DownloadAsync(http, new Uri("https://census.test/census.py"), TimeSpan.Zero);

        if (succeeds)
            Assert.Equal("census"u8.ToArray(), await download());
        else
            await Assert.ThrowsAsync<HttpRequestException>(download);
        Assert.Equal(4, handler.Requests);
    }

    private sealed class FailingFirst(int failures) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
            => ++Requests > failures
                ? Task.FromResult(new HttpResponseMessage { Content = new StringContent("census") })
                : Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable));
    }
}

/// <summary>Runs alone, like <see cref="ContractTests"/>: installing takes threads and time.</summary>
[Collection(nameof(ContractTests))]
public sealed class CensusTests(CensusScript census) : IClassFixture<CensusScript>
{
    [Fact]
    public async Task The_census_finds_no_difference_with_the_contract()
    {
        var (exitCode, output) = await census.RunAsync(DocsPagesTests.Full("."));

        Assert.True(exitCode == 0, output);
    }

    [Fact]
    public async Task The_census_fails_on_an_added_public_method()
    {
        var copy = Directory.CreateTempSubdirectory("poli-page-surface-").FullName;
        try
        {
            var surface = JsonNode.Parse(await File.ReadAllTextAsync(DocsPagesTests.Full("surface.map")))!;
            var files = surface["files"]!.AsArray().Concat(surface["codes"]!.AsArray())
                .Select(node => node!.GetValue<string>())
                .Append("surface.map");
            foreach (var file in files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(copy, file))!);
                File.Copy(DocsPagesTests.Full(file), Path.Combine(copy, file));
            }

            var render = Path.Combine(copy, "src/PoliPage/Render.cs");
            var code = await File.ReadAllTextAsync(render);
            await File.WriteAllTextAsync(
                render, code.Insert(code.LastIndexOf('}'), "    public void FakeMethod() { }\n"));

            var (exitCode, output) = await census.RunAsync(copy);

            Assert.NotEqual(0, exitCode);
            Assert.Equal("Render: extra method render.FakeMethod", output);
        }
        finally
        {
            Directory.Delete(copy, recursive: true);
        }
    }
}
