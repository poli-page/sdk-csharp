using System.Diagnostics;
using Xunit;

namespace PoliPage.Tests;

/// <summary>Programs run by the tests of the repository's own tooling.</summary>
internal static class Cli
{
    /// <summary>Runs a program to its end: its exit code, then its stdout and stderr.</summary>
    public static Task<(int ExitCode, string Output)> RunAsync(
        string workingDirectory, string program, params string[] arguments)
        => RunAsync(new ProcessStartInfo(program, arguments) { WorkingDirectory = workingDirectory });

    /// <summary>The same, for a program that also needs its environment set.</summary>
    public static async Task<(int ExitCode, string Output)> RunAsync(ProcessStartInfo start)
    {
        start.RedirectStandardOutput = true;
        start.RedirectStandardError = true;
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, (await output + await errors).ReplaceLineEndings("\n").TrimEnd('\n'));
    }

    public static async Task SucceedAsync(string workingDirectory, string program, params string[] arguments)
    {
        var (exitCode, output) = await RunAsync(workingDirectory, program, arguments);
        Assert.True(exitCode == 0, $"{program} {string.Join(' ', arguments)}\n{output}");
    }
}

/// <summary>A new directory, deleted on dispose.</summary>
internal sealed class TempDirectory : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("poli-page-test-").FullName;

    public void Dispose()
    {
        // Git marks its objects read-only, which Windows refuses to delete.
        foreach (var file in Directory.EnumerateFiles(Path, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(Path, recursive: true);
    }
}
