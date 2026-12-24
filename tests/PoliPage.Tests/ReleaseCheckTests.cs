using FluentAssertions;
using PoliPage.Tests.Contract;
using Xunit;

namespace PoliPage.Tests;

/// <summary>
/// <c>scripts/check-contract-version.sh</c> on a small repository of its own: a release may break
/// the public API only with the bump that allows a break. Runs alone, like
/// <see cref="ContractTests"/>: a build takes threads and time.
/// </summary>
[Collection(nameof(ContractTests))]
public sealed class ReleaseCheckTests
{
    private const string Kept = "public void Keep() { }";
    private const string Unchanged = Kept + "public void Removed(int documentId) { }";
    private const string Renamed = Kept + "public void Removed(int id) { }";

    /// <param name="released">The last release, or null for a clone without any release tag.</param>
    /// <param name="next">The version to release.</param>
    /// <param name="members">The public members of the version to release.</param>
    /// <param name="error">What the refusal says, or null when the check passes.</param>
    [UnixTheory]
    [InlineData("0.1.0", "0.1.1", Kept, "CP0002")]
    [InlineData("0.1.0", "0.1.1-rc.1", Kept, "CP0002")]
    [InlineData("0.1.0", "0.1.1", Renamed, "CP0017")]
    [InlineData("0.1.0", "0.1.1", Unchanged, null)]
    [InlineData("0.1.0", "0.2.0", Kept, null)]
    [InlineData("1.0.0", "1.1.0", Kept, "CP0002")]
    [InlineData("1.0.0", "2.0.0", Kept, null)]
    [InlineData(null, "0.1.1", Unchanged, "git fetch --tags")]
    public async Task A_public_API_break_needs_a_breaking_bump(
        string? released, string next, string members, string? error)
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
        if (released is not null)
        {
            await ReleaseAsync(sdk, "0.0.1", Kept);
            await ReleaseAsync(sdk, released, Unchanged);
        }

        await WriteAsync(sdk, next, members);

        var (exitCode, output) = await Cli.RunAsync(
            sdk, "env", $"API_CONTRACT_REMOTE={contract}", $"TMPDIR={directory.Path}",
            "bash", "scripts/check-contract-version.sh");

        if (error is null)
        {
            exitCode.Should().Be(0, output);
        }
        else
        {
            exitCode.Should().NotBe(0, output);
            output.Should().Contain(error).And.Contain("check-contract-version: ");
            if (released is not null)
            {
                output.Should().Contain("Removed(")
                    .And.Contain($"check-contract-version: release v{next} breaks the public API of v{released}");
            }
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
