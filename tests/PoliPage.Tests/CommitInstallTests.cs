using System.Diagnostics;
using System.Xml.Linq;
using FluentAssertions;
using PoliPage.Tests.Contract;
using Xunit;

namespace PoliPage.Tests;

/// <summary>
/// An integration that follows main references the project in a checkout of a commit.
/// Runs alone, like <see cref="ContractTests"/>: a build takes threads and time.
/// </summary>
[Collection(nameof(ContractTests))]
public sealed class CommitInstallTests
{
    [Fact]
    public void Main_carries_the_version_of_the_next_release()
    {
        // The release is refused unless its major.minor is the pinned contract's.
        var label = File.ReadAllText(DocsPagesTests.Full("api-contract.pin")).Split(' ')[1];
        var majorMinor = string.Join('.', Version(DocsPagesTests.Full(".")).Split('.')[..2]);

        label.Should().StartWith($"v{majorMinor}.");
    }

    [Fact]
    public async Task A_project_reference_to_a_checkout_of_this_commit_gets_the_real_version()
    {
        using var directory = new TempDirectory();
        var checkout = Path.Combine(directory.Path, "checkout");
        await Cli.SucceedAsync(directory.Path, "git", "clone", "--quiet", DocsPagesTests.Full("."), checkout);
        var consumer = Directory.CreateDirectory(Path.Combine(directory.Path, "consumer")).FullName;
        await File.WriteAllTextAsync(Path.Combine(consumer, "Consumer.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net8.0</TargetFramework>
              </PropertyGroup>
              <ItemGroup>
                <ProjectReference Include="../checkout/src/PoliPage/PoliPage.csproj" />
              </ItemGroup>
            </Project>
            """);

        await Cli.SucceedAsync(consumer, "dotnet", "build", "--output", "out", "--disable-build-servers");

        var installed = FileVersionInfo.GetVersionInfo(Path.Combine(consumer, "out", "PoliPage.dll"));
        installed.ProductVersion!.Split('+')[0].Should().Be(Version(checkout));
    }

    private static string Version(string repository)
        => XDocument.Load(Path.Combine(repository, "Directory.Build.props")).Descendants("Version").Single().Value;
}
