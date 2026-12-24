using FluentAssertions;
using PoliPage.Tests.Contract;
using Xunit;

namespace PoliPage.Tests;

/// <summary>
/// <c>scripts/check-contract-version.sh</c> on a small repository of its own: a release may remove
/// a public symbol only with the bump that allows a break. Runs alone, like
/// <see cref="ContractTests"/>: a build takes threads and time.
/// </summary>
[Collection(nameof(ContractTests))]
public sealed class ReleaseCheckTests
{
    private const string Kept = "public void Keep() { }";
    private const string Removable = "public void Removed() { }";

    [UnixTheory]
    [InlineData("0.1.0", "0.1.1", true, false)]
    [InlineData("0.1.0", "0.1.1-rc.1", true, false)]
    [InlineData("0.1.0", "0.1.1", false, true)]
    [InlineData("0.1.0", "0.2.0", true, true)]
    [InlineData("1.0.0", "1.1.0", true, false)]
    [InlineData("1.0.0", "2.0.0", true, true)]
    public async Task A_removed_public_symbol_needs_a_breaking_bump(
        string released, string next, bool removes, bool passes)
    {
        using var directory = new TempDirectory();
        var contract = Directory.CreateDirectory(Path.Combine(directory.Path, "contract")).FullName;
        var sdk = Directory.CreateDirectory(Path.Combine(directory.Path, "sdk")).FullName;
        Directory.CreateDirectory(Path.Combine(sdk, "scripts"));
        Directory.CreateDirectory(Path.Combine(sdk, "src", "PoliPage"));

        // The contract repository: one commit, stable for the major.minor of the next release.
        await GitAsync(contract, "init", "--quiet");
        await GitAsync(contract, "commit", "--quiet", "--allow-empty", "-m", "contract");
        await GitAsync(contract, "tag", $"v{string.Join('.', next.Split('.')[..2])}.0");
        var (_, sha) = await Cli.RunAsync(contract, "git", "rev-parse", "HEAD");

        File.Copy(
            DocsPagesTests.Full("scripts/check-contract-version.sh"),
            Path.Combine(sdk, "scripts", "check-contract-version.sh"));
        await File.WriteAllTextAsync(Path.Combine(sdk, "api-contract.pin"), $"{sha} v9.9.9\n");
        await File.WriteAllTextAsync(Path.Combine(sdk, "src", "PoliPage", "PoliPage.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
            </Project>
            """);

        // An older release without Removed(): the check compares with the last one, not this one.
        await GitAsync(sdk, "init", "--quiet");
        await ReleaseAsync(sdk, "0.0.1", Kept);
        await ReleaseAsync(sdk, released, Kept + Removable);
        await WriteAsync(sdk, next, removes ? Kept : Kept + Removable);

        var (exitCode, output) = await Cli.RunAsync(
            sdk, "env", $"API_CONTRACT_REMOTE={contract}", $"TMPDIR={directory.Path}",
            "bash", "scripts/check-contract-version.sh");

        if (passes)
        {
            exitCode.Should().Be(0, output);
        }
        else
        {
            exitCode.Should().NotBe(0, output);
            output.Should().Contain("CP0002").And.Contain("Removed()")
                .And.Contain($"check-contract-version: release v{next} breaks the public API of v{released}");
        }
    }

    private static Task GitAsync(string repository, params string[] arguments)
        => Cli.SucceedAsync(repository, "git", [
            "-c", "user.name=test", "-c", "user.email=test@example.invalid",
            "-c", "commit.gpgsign=false", "-c", "tag.gpgsign=false",
            .. arguments]);

    private static async Task WriteAsync(string sdk, string version, string members)
    {
        await File.WriteAllTextAsync(
            Path.Combine(sdk, "Directory.Build.props"),
            $"<Project><PropertyGroup><Version>{version}</Version></PropertyGroup></Project>\n");
        await File.WriteAllTextAsync(
            Path.Combine(sdk, "src", "PoliPage", "Client.cs"),
            $"namespace PoliPage;\npublic class Client {{ {members} }}\n");
    }

    private static async Task ReleaseAsync(string sdk, string version, string members)
    {
        await WriteAsync(sdk, version, members);
        await GitAsync(sdk, "add", ".");
        await GitAsync(sdk, "commit", "--quiet", "-m", version);
        await GitAsync(sdk, "tag", $"v{version}");
    }
}

/// <summary>Skipped on Windows, where <c>bash</c> may be the one of WSL.</summary>
public sealed class UnixTheoryAttribute : TheoryAttribute
{
    public UnixTheoryAttribute()
    {
        if (OperatingSystem.IsWindows())
            Skip = "Unix only: it runs a bash script.";
    }
}
