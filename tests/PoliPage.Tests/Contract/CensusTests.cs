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

    public async Task InitializeAsync()
    {
        var pin = await File.ReadAllTextAsync(DocsPagesTests.Full("api-contract.pin"));
        var source = $"https://raw.githubusercontent.com/poli-page/api-contract/{pin.Split(' ')[0]}/census/";
        Directory.CreateDirectory(Path.Combine(_directory, "queries"));
        using var http = new HttpClient();
        foreach (var file in new[] { "census.py", "requirements.txt", "queries/csharp.scm" })
        {
            var content = await http.GetByteArrayAsync(new Uri(source + file));
            await File.WriteAllBytesAsync(Path.Combine(_directory, file), content);
        }

        await SucceedAsync(OperatingSystem.IsWindows() ? "python" : "python3", "-I", "-m", "venv", "venv");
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

    private async Task SucceedAsync(string program, params string[] arguments)
    {
        var (exitCode, output) = await StartAsync(_directory, program, arguments);
        Assert.True(exitCode == 0, $"{program} {string.Join(' ', arguments)}\n{output}");
    }

    private static async Task<(int ExitCode, string Output)> StartAsync(
        string workingDirectory, string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, (await output + await errors).ReplaceLineEndings("\n").TrimEnd('\n'));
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
