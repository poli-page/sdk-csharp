using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace PoliPage.Tests;

/// <summary>
/// The pages hold no C# of their own: a page imports a file of <c>examples/</c>, which
/// <see cref="DocsExamplesTests"/> runs.
/// </summary>
public sealed partial class DocsPagesTests
{
    private const string Docs = "docs/src/content/docs/";

    private static readonly string[] Pages =
    [
        Docs + "getting-started/quick-start.mdx",
        Docs + "production/cancellation.mdx",
        Docs + "production/errors.mdx",
        Docs + "production/observability.mdx",
        Docs + "production/retries-and-idempotency.mdx",
        Docs + "support/migration.mdx",
    ];

    /// <summary>The fences a page may hold, and their lines: commands and settings, no SDK code.</summary>
    private static readonly Dictionary<string, string[]> AllowedLines = new(StringComparer.Ordinal)
    {
        ["bash"] = ["export POLI_PAGE_API_KEY=pp_sandbox_x   # replace with your full key"],
        ["yaml"] = [],
        ["json"] = [],
    };

    public static TheoryData<string> PageNames => new(Pages);

    [GeneratedRegex(
        @"^```(?<lang>[^\n]*)\n(?<body>.*?)^```$",
        RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex Fence();

    [GeneratedRegex(
        @"^import (?<name>\w+) from '@examples/(?<file>[^'?]+)\?raw';$",
        RegexOptions.Multiline | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex RawImport();

    [Theory]
    [MemberData(nameof(PageNames))]
    public void Page_has_no_inline_CSharp_and_only_allowed_commands(string page)
    {
        var text = Read(page);
        var fences = Fence().Matches(text);

        // Every ``` line is one end of a matched fence: no indented or unclosed fence slips by.
        text.Split('\n').Count(l => l.TrimStart().StartsWith("```", StringComparison.Ordinal))
            .Should().Be(2 * fences.Count);
        text.Should().NotContain("<Code code=\"").And.NotContain("<Code code={`");

        foreach (Match fence in fences)
        {
            var language = fence.Groups["lang"].Value;
            var body = fence.Groups["body"].Value;

            AllowedLines.Should().ContainKey(language, $"SDK code is embedded from examples/:\n{body}");
            body.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().BeSubsetOf(AllowedLines[language]);
        }
    }

    [Theory]
    [MemberData(nameof(PageNames))]
    public void Embedded_example_exists_and_is_shown(string page)
    {
        var text = Read(page);
        var imports = RawImport().Matches(text);

        imports.Should().NotBeEmpty();
        foreach (Match import in imports)
        {
            File.Exists(Full("examples/" + import.Groups["file"].Value)).Should().BeTrue(import.Value);
            text.Should().Contain($"<Code code={{{import.Groups["name"].Value}}} lang=\"csharp\" />");
        }
    }

    [Fact]
    public void Every_docs_example_is_on_a_page()
    {
        var shown = Pages
            .Select(Read)
            .SelectMany(text => RawImport().Matches(text))
            .Select(m => m.Groups["file"].Value)
            .ToHashSet(StringComparer.Ordinal);

        var files = Directory.GetFiles(Full("examples/docs"), "*.cs").Select(f => "docs/" + Path.GetFileName(f));

        files.Should().NotBeEmpty().And.OnlyContain(f => shown.Contains(f));
    }

    internal static string Full(string path) => Path.Combine(RepositoryRoot(), path);

    private static string Read(string path)
        => File.ReadAllText(Full(path)).Replace("\r\n", "\n", StringComparison.Ordinal);

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PoliPage.sln")))
                return dir.FullName;
        }

        throw new InvalidOperationException($"no PoliPage.sln above {AppContext.BaseDirectory}");
    }
}
