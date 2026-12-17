using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// A feature designed under docs/features/&lt;feature&gt;/ holds the five pages the design guide asks for, states
/// each user story once, and says how each rule without a scenario is checked. <see cref="AcceptanceCoverageTests"/>
/// holds the link between a rule and its scenarios.
/// </summary>
public sealed class FeatureDesignPagesTests
{
    private const string _acceptance = "acceptation.md";

    private const string _rules = "regles.md";

    private const string _withoutScenario = "## Règles sans scénario";

    private static readonly string[] _pages = ["besoin.md", _rules, _acceptance, "domaine.md", "ecrans.md"];

    private static readonly string[] _citing = ["docs", "conception"];

    private static readonly Regex _story = new(
        @"^#+ (?<id>US-\d+-\d+[a-z]?) ",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Multiline,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _rule = new(
        @"^\| (?<id>R(?:B|-[A-Z]+)-\d+(?:-\d+[a-z]?)?) \| *(?<rest>[^|\r\n]*)",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Multiline,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _tag = new(
        @"@(?<id>R(?:B|-[A-Z]+)-\d+(?:-\d+[a-z]?)?)(?=\s|$)",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _outline = new(
        @"^[ \t]*Plan du scénario ?:(?<name>[^\r\n]*)(?<steps>(?:\r?\n(?![ \t]*(?:Exemples ?:|Scénario ?:|Plan du scénario ?:|@|```))[^\r\n]*)*)(?:\r?\n[ \t]*Exemples ?:[ \t]*\r?\n[ \t]*(?<header>\|[^\r\n]*))?",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Multiline,
        TimeSpan.FromSeconds(5));

    private static readonly Regex _variable = new(
        @"<(?<name>[^>\r\n]+)>",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _citation = new(
        @"\bR-[A-Z]{3}-\d+\b",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    [Fact]
    public void EveryDesignedFeature_HasItsPages_ItsStoriesOnce_AndAProofForEachRule()
    {
        string features = Path.Combine(ProjectReferenceGraph.RepositoryRoot, "docs", "features");
        Dictionary<string, string> pages = RepositoryTree.SourceFiles(features, "*.md")
            .ToDictionary(file => RepositoryTree.Relative(features, file), File.ReadAllText, StringComparer.Ordinal);

        pages.Keys.ShouldContain(
            page => page.EndsWith($"/{_rules}", StringComparison.Ordinal),
            "the rule reads docs/features/<feature>/ and found no designed feature.");

        Problems(pages).ShouldBeEmpty("docs/guides/concevoir-une-feature.md says what each page holds.");
    }

    [Fact]
    public void TheRule_RefusesEachDefect_AndAcceptsACompleteFeature()
    {
        Problems(Feature()).ShouldBeEmpty();

        Dictionary<string, string> missing = Feature();
        missing.Remove("a/ecrans.md");
        Problems(missing).ShouldBe(["a: ecrans.md is missing"]);

        Dictionary<string, string> twice = Feature();
        twice["a/acceptation.md"] += "\n## US-01-01 — Again\n";
        Problems(twice).ShouldBe(["US-01-01 is stated 2 times: a/acceptation.md"]);

        Dictionary<string, string> unproved = Feature();
        unproved["a/regles.md"] += "| R-LOC-03 | A third rule. | Domaine | à coder |\n";
        Problems(unproved).ShouldBe(["a/regles.md: R-LOC-03 has no scenario, and no row under 'Règles sans scénario'"]);

        Dictionary<string, string> stale = Feature();
        stale["a/acceptation.md"] += "| R-LOC-01 | A unit test. |\n";
        Problems(stale).ShouldBe(["a/acceptation.md: R-LOC-01 has a scenario, so its row under 'Règles sans scénario' goes"]);

        Dictionary<string, string> empty = Feature();
        empty["a/acceptation.md"] = empty["a/acceptation.md"].Replace("An architecture test.", "", StringComparison.Ordinal);
        Problems(empty).ShouldBe(["a/regles.md: R-LOC-02 has no scenario, and no row under 'Règles sans scénario'"]);
    }

    [Fact]
    public void EveryVariableOfAScenarioOutline_HasItsColumn()
    {
        string features = Path.Combine(ProjectReferenceGraph.RepositoryRoot, "docs", "features");
        (string Page, string Text)[] pages = [.. RepositoryTree.SourceFiles(features, _acceptance)
            .Select(file => (RepositoryTree.Relative(features, file), File.ReadAllText(file)))];

        pages.ShouldContain(page => _outline.IsMatch(page.Text), "the rule reads the acceptance pages and found no outline.");

        pages.SelectMany(page => OutlineProblems(page.Page, page.Text))
            .ShouldBeEmpty("In a 'Plan du scénario', <name> takes its values from the column 'name' under 'Exemples'.");
    }

    [Fact]
    public void TheOutlineRule_RefusesAVariableWithoutAColumn_AndAColumnWithoutAVariable()
    {
        const string outline = "Plan du scénario: A\n  Quand il tente de <action>\n\n  Exemples:\n    | action |\n    | lire |\n";

        OutlineProblems("a", outline).ShouldBeEmpty();
        OutlineProblems("a", outline.Replace("| action |", "| geste |", StringComparison.Ordinal))
            .ShouldBe(["a: 'A' has <action> without a column", "a: 'A' has the column 'geste' without a variable"]);
        OutlineProblems("a", "Plan du scénario: B\n  Quand il tente de <action>\n")
            .ShouldBe(["a: 'B' has <action> without a column"]);
    }

    private static IEnumerable<string> OutlineProblems(string page, string text)
    {
        foreach (Match outline in _outline.Matches(text))
        {
            string name = outline.Groups["name"].Value.Trim();
            string[] columns = [.. outline.Groups["header"].Value
                .Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
            string[] variables = [.. _variable.Matches(outline.Groups["steps"].Value)
                .Select(match => match.Groups["name"].Value)
                .Distinct(StringComparer.Ordinal)];

            foreach (string variable in variables.Except(columns, StringComparer.Ordinal))
            {
                yield return $"{page}: '{name}' has <{variable}> without a column";
            }

            foreach (string column in columns.Except(variables, StringComparer.Ordinal))
            {
                yield return $"{page}: '{name}' has the column '{column}' without a variable";
            }
        }
    }

    [Fact]
    public void EveryRuleAPageCites_IsStatedInTheRulesOfAFeature()
    {
        string root = ProjectReferenceGraph.RepositoryRoot;
        Dictionary<string, string> pages = _citing
            .SelectMany(folder => RepositoryTree.SourceFiles(Path.Combine(root, folder), "*.md"))
            .Select(file => (Path: RepositoryTree.Relative(root, file), File: file))
            .Where(page => !page.Path.StartsWith("docs/plans/", StringComparison.Ordinal))
            .ToDictionary(page => page.Path, page => File.ReadAllText(page.File), StringComparer.Ordinal);

        pages.Keys.ShouldContain(
            page => page.StartsWith("conception/", StringComparison.Ordinal),
            "the rule reads conception/ and found no page.");

        Unknown(pages).ShouldBeEmpty("A rule that is gone leaves every page that cites it, in the same commit.");
    }

    [Fact]
    public void TheCitationRule_NamesThePageAndTheRule()
    {
        Dictionary<string, string> pages = new(StringComparer.Ordinal)
        {
            ["docs/features/a/regles.md"] = "| R-LOC-01 | A rule. | Domaine | à coder |\n",
            ["conception/a.md"] = "See R-LOC-01, then R-LOC-99.",
        };

        Unknown(pages).ShouldBe(["conception/a.md: R-LOC-99 is stated in no regles.md"]);
    }

    private static IEnumerable<string> Unknown(Dictionary<string, string> pages)
    {
        HashSet<string> stated = [.. pages
            .Where(page => page.Key.EndsWith($"/{_rules}", StringComparison.Ordinal))
            .SelectMany(page => _rule.Matches(page.Value).Select(match => match.Groups["id"].Value))];

        return pages.SelectMany(page => _citation.Matches(page.Value)
            .Select(match => match.Value)
            .Distinct(StringComparer.Ordinal)
            .Where(id => !stated.Contains(id))
            .Select(id => $"{page.Key}: {id} is stated in no regles.md"));
    }

    private static Dictionary<string, string> Feature() => new(StringComparer.Ordinal)
    {
        ["a/besoin.md"] = "# A\n",
        ["a/regles.md"] = "| R-LOC-01 | A rule. | US-01-01 | à coder |\n| R-LOC-02 | Another. | Domaine | à coder |\n",
        ["a/acceptation.md"] =
            "## US-01-01 — A story\n@US-01-01 @R-LOC-01\nScénario: ...\n\n"
            + $"{_withoutScenario}\n\n| Règle | Comment on la vérifie |\n|---|---|\n| R-LOC-02 | An architecture test. |\n",
        ["a/domaine.md"] = "# A\n",
        ["a/ecrans.md"] = "# A\n",
    };

    private static IEnumerable<string> Problems(Dictionary<string, string> pages)
    {
        string[] features = [.. pages.Keys.Where(page => page.Contains('/', StringComparison.Ordinal))
            .Select(page => page[..page.IndexOf('/', StringComparison.Ordinal)])
            .Distinct(StringComparer.Ordinal)];

        (string Id, string Page)[] stories = [.. pages
            .Where(page => page.Key.EndsWith($"/{_acceptance}", StringComparison.Ordinal))
            .SelectMany(page => _story.Matches(page.Value).Select(match => (match.Groups["id"].Value, page.Key)))];

        string[] acceptance = [.. pages.Where(page => page.Key.EndsWith($"/{_acceptance}", StringComparison.Ordinal)).Select(page => page.Value)];
        HashSet<string> tagged = [.. acceptance.SelectMany(text => _tag.Matches(text).Select(match => match.Groups["id"].Value))];
        HashSet<string> proved = [.. acceptance.SelectMany(ProvedWithoutScenario)];

        return
        [
            .. features.SelectMany(feature => _pages
                .Where(page => !pages.ContainsKey($"{feature}/{page}"))
                .Select(page => $"{feature}: {page} is missing")),
            .. stories.GroupBy(story => story.Id, StringComparer.Ordinal)
                .Where(story => story.Count() > 1)
                .Select(story => $"{story.Key} is stated {story.Count()} times: {string.Join(", ", story.Select(found => found.Page).Distinct(StringComparer.Ordinal))}"),
            .. pages.Where(page => page.Key.EndsWith($"/{_rules}", StringComparison.Ordinal))
                .SelectMany(page => _rule.Matches(page.Value).Select(match => (Id: match.Groups["id"].Value, page.Key)))
                .Where(rule => !tagged.Contains(rule.Id) && !proved.Contains(rule.Id))
                .Select(rule => $"{rule.Key}: {rule.Id} has no scenario, and no row under 'Règles sans scénario'"),
            .. pages.Where(page => page.Key.EndsWith($"/{_acceptance}", StringComparison.Ordinal))
                .SelectMany(page => ProvedWithoutScenario(page.Value).Select(id => (Id: id, page.Key)))
                .Where(row => tagged.Contains(row.Id))
                .Select(row => $"{row.Key}: {row.Id} has a scenario, so its row under 'Règles sans scénario' goes"),
        ];
    }

    private static IEnumerable<string> ProvedWithoutScenario(string acceptance)
    {
        int start = acceptance.IndexOf(_withoutScenario, StringComparison.Ordinal);

        if (start < 0)
        {
            return [];
        }

        int end = acceptance.IndexOf("\n## ", start, StringComparison.Ordinal);

        return _rule.Matches(end < 0 ? acceptance[start..] : acceptance[start..end])
            .Where(match => !string.IsNullOrWhiteSpace(match.Groups["rest"].Value))
            .Select(match => match.Groups["id"].Value);
    }
}
