using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// A page says which test holds a rule by naming its class. <c>DocumentationCitationTests</c> checks paths and file
/// names, not class names: a test renamed or removed would leave the page claiming a guarantee nothing holds.
/// </summary>
public sealed partial class CitedTestClassTests
{
    private static readonly string[] _citingFolders = ["docs", "conception"];

    private static readonly string[] _citingRootFiles = ["AGENTS.md", "CONTRIBUTING.md", "README.md"];

    private static string Root => ProjectReferenceGraph.RepositoryRoot;

    [Fact]
    public void EveryTestClassAPageCites_Exists()
    {
        HashSet<string> declared =
        [
            .. RepositoryTree.SourceFiles(Path.Combine(Root, "tests"), "*.cs")
                .SelectMany(file => DeclaredClass().Matches(File.ReadAllText(file)))
                .Select(match => match.Groups["name"].Value),
        ];
        declared.ShouldContain(nameof(CitedTestClassTests), "The test classes of tests/ were not read.");

        var citations = CitingPages()
            .SelectMany(page => CitedClass().Matches(File.ReadAllText(page))
                .Select(match => (Page: RepositoryTree.Relative(page), Name: match.Groups["name"].Value)))
            .ToList();
        citations.ShouldNotBeEmpty("No page cites a test class: the rule would hold nothing.");

        string[] missing = [.. citations.Where(cited => !declared.Contains(cited.Name)).Select(cited => $"{cited.Page}: `{cited.Name}`").Distinct()];

        missing.ShouldBeEmpty(
            "A page names a test class that tests/ does not declare, so the guarantee it claims is held by nothing. "
            + "Name the class that holds it, or say in prose that the test is still to write.");
    }

    [Fact]
    public void TheMatchers_AreSensitive()
    {
        CitedClass().Matches("Held by `SpaceAccessTests`, by `tests` and by `<Feature>Tests`; see `FilesController`.")
            .Select(match => match.Groups["name"].Value)
            .ShouldBe(["SpaceAccessTests"]);
        DeclaredClass().Match("public sealed partial class CitedTestClassTests").Groups["name"].Value.ShouldBe("CitedTestClassTests");
        DeclaredClass().Match("internal static class RuleAssertions").Groups["name"].Value.ShouldBe("RuleAssertions");
    }

    private static IEnumerable<string> CitingPages() =>
        _citingFolders
            .SelectMany(folder => RepositoryTree.SourceFiles(Path.Combine(Root, folder), "*.md", "plans", "code-templates"))
            .Concat(_citingRootFiles.Select(file => Path.Combine(Root, file)).Where(File.Exists));

    [GeneratedRegex(@"`(?<name>[A-Z]\w*Tests)`")]
    private static partial Regex CitedClass();

    [GeneratedRegex(@"\b(?:class|record|struct)\s+(?<name>[A-Z]\w*)")]
    private static partial Regex DeclaredClass();
}
