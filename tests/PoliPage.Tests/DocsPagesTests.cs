using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace PoliPage.Tests;

/// <summary>
/// The pages hold no C# of their own: a docs page imports a file of <c>examples/</c>, which
/// <see cref="DocsExamplesTests"/> runs. GitHub cannot include a file, so a README fence is a
/// copy of one, under <c>&lt;!-- example: path --&gt;</c>.
/// </summary>
public sealed partial class DocsPagesTests
{
    private const string Docs = "docs/src/content/docs/";

    private static readonly string[] Pages =
    [
        "README.md",
        Docs + "concepts/authentication.mdx",
        Docs + "concepts/configuration.mdx",
        Docs + "concepts/output-handling.mdx",
        Docs + "concepts/render-modes.mdx",
        Docs + "getting-started/install.mdx",
        Docs + "getting-started/quick-start.mdx",
        Docs + "production/cancellation.mdx",
        Docs + "production/errors.mdx",
        Docs + "production/observability.mdx",
        Docs + "production/retries-and-idempotency.mdx",
        Docs + "support/migration.mdx",
    ];

    /// <summary>The fences a page may hold, and their lines: commands, no SDK code.</summary>
    private static readonly Dictionary<string, string[]> AllowedLines = new(StringComparer.Ordinal)
    {
        ["bash"] =
        [
            "dotnet add package PoliPage",
            "git clone https://github.com/poli-page/sdk-csharp.git ../sdk-csharp",
            "git -C ../sdk-csharp checkout <commit>",
            "dotnet add reference ../sdk-csharp/src/PoliPage/PoliPage.csproj",
            "dotnet run --project samples/Demo",
            "export POLI_PAGE_API_KEY=pp_sandbox_x   # replace with your full key",
        ],
    };

    /// <summary>Fences that are no SDK code and no command: left as they are.</summary>
    private static readonly string[] FreeLanguages = ["text", "xml"];

    public static TheoryData<string> PageNames => new(Pages);

    public static TheoryData<string> DocsPageNames => new(Pages.Where(p => p.StartsWith(Docs, StringComparison.Ordinal)));

    [GeneratedRegex(
        @"(?:<!-- example: (?<file>\S+) -->\n)?^```(?<lang>[^\n]*)\n(?<body>.*?)^```$",
        RegexOptions.Multiline | RegexOptions.Singleline | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex Fence();

    [GeneratedRegex(
        @"^import (?<name>\w+) from '@examples/(?<file>[^'?]+)\?raw';$",
        RegexOptions.Multiline | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex RawImport();

    /// <summary>A line that gives <c>PoliPage</c> as the name of an activity source.</summary>
    [GeneratedRegex(
        @"^(?=.*(activity source|source name|AddSource)).*[`""]PoliPage[`""].*$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex SdkActivitySource();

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
            var file = fence.Groups["file"];

            if (language == "csharp" && page == "README.md")
            {
                file.Success.Should().BeTrue($"this fence is not a copy of an example file:\n{body}");
                body.Should().Be(Read(file.Value), $"the fence copies {file.Value}");
            }
            else if (AllowedLines.TryGetValue(language, out var allowed))
            {
                body.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().BeSubsetOf(allowed);
            }
            else
            {
                FreeLanguages.Should().Contain(language);
            }
        }
    }

    [Theory]
    [MemberData(nameof(PageNames))]
    public void Page_names_no_activity_source_of_the_SDK(string page)
        => SdkActivitySource().Matches(Read(page)).Should().BeEmpty("the SDK creates no activity source");

    [Theory]
    [MemberData(nameof(DocsPageNames))]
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
            .SelectMany(text => RawImport().Matches(text).Concat(Fence().Matches(text)))
            .Select(m => m.Groups["file"].Value.Replace("examples/", "", StringComparison.Ordinal))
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
