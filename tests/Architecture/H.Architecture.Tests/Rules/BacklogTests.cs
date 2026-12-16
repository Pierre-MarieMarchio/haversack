using System.Globalization;
using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// The sprint pages under conception/backlog/ hold every story and every rule a feature must prove, number each ticket
/// once, and name only tickets that exist. A cited story brings the rules its scenarios carry.
/// </summary>
public sealed class BacklogTests
{
    private static readonly Regex _ticket = new(
        @"^(?:#{2,4}|\|) (?<id>T\d+) — ",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Multiline,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _ticketCited = new(
        @"\bT\d+\b",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _storyStated = new(
        @"^#+ (?<id>US-\d+-\d+) ",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Multiline,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _ruleStated = new(
        @"^\| (?<id>R(?:B-\d+|-[A-Z]+)-\d+)[a-z]? \|",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture | RegexOptions.Multiline,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _tags = new(
        @"^[ \t]*@[^\r\n]+",
        RegexOptions.CultureInvariant | RegexOptions.Multiline,
        TimeSpan.FromSeconds(1));

    private static readonly Regex _cited = new(
        @"\b(?<prefix>(?:US-\d+|RB-\d+|R-[A-Z]+)-)(?<from>\d+)(?: à \k<prefix>(?<to>\d+))?",
        RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture,
        TimeSpan.FromSeconds(1));

    [Fact]
    public void EveryStoryAndRuleHasATicket_AndEveryTicketItsOwnNumber()
    {
        string root = ProjectReferenceGraph.RepositoryRoot;
        string[] sprints = [.. Pages(Path.Combine(root, "conception", "backlog"), "sprint-*.md")];
        string[] acceptance = [.. Pages(Path.Combine(root, "docs", "features"), "acceptation.md")];
        string[] rules = [.. Pages(Path.Combine(root, "docs", "features"), "regles.md")];

        sprints.ShouldNotBeEmpty("the rule reads conception/backlog/ and found no sprint.");
        acceptance.ShouldNotBeEmpty("the rule reads docs/features/ and found no acceptance page.");
        rules.ShouldNotBeEmpty("the rule reads docs/features/ and found no page of rules.");

        Problems(sprints, acceptance, rules).ShouldBeEmpty("A ticket carries each story and each rule.");
    }

    [Fact]
    public void TheRule_NamesTheStoryTheRuleAndTheTicket()
    {
        string[] acceptance = ["### US-01-01 — A\n@US-01-01 @R-LOC-01\n### US-01-02 — B\n@US-01-02 @R-LOC-02\n### US-01-03 — C\n"];
        string[] rules = ["| R-LOC-01 | A |\n| R-LOC-02 | B |\n| R-LOC-03 | C |\n"];

        Problems(["### T1 — One\nUS-01-01 à US-01-03\n\n| T2 — Two | R-LOC-03 | T1 |\n"], acceptance, rules).ShouldBeEmpty();
        Problems(["### T1 — One\nUS-01-01, US-01-03\n", "| T1 — Again | — | T9 |\n"], acceptance, rules).ShouldBe(
            ["US-01-02 is in no ticket", "R-LOC-02 is in no ticket", "R-LOC-03 is in no ticket", "T1 is given to two tickets", "T9 is cited and is no ticket"]);
    }

    private static IEnumerable<string> Pages(string folder, string pattern) =>
        RepositoryTree.SourceFiles(folder, pattern).Select(File.ReadAllText);

    private static IEnumerable<string> Problems(string[] sprints, string[] acceptance, string[] rules)
    {
        string[] tickets = [.. sprints.SelectMany(page => _ticket.Matches(page).Select(match => match.Groups["id"].Value))];
        HashSet<string> planned = [.. sprints.SelectMany(Cited)];
        string[] carried = [.. acceptance
            .SelectMany(page => _tags.Matches(page).Select(match => Cited(match.Value).ToArray()))
            .Where(tags => tags.Any(tag => tag.StartsWith("US-", StringComparison.Ordinal) && planned.Contains(tag)))
            .SelectMany(tags => tags)];
        planned.UnionWith(carried);

        IEnumerable<string> forgotten = acceptance
            .SelectMany(page => _storyStated.Matches(page).Select(match => match.Groups["id"].Value))
            .Concat(rules.SelectMany(page => _ruleStated.Matches(page).Select(match => match.Groups["id"].Value)))
            .Except(planned, StringComparer.Ordinal)
            .Select(id => $"{id} is in no ticket");
        IEnumerable<string> repeated = tickets
            .CountBy(ticket => ticket, StringComparer.Ordinal)
            .Where(ticket => ticket.Value > 1)
            .Select(ticket => $"{ticket.Key} is given to two tickets");
        IEnumerable<string> unknown = sprints
            .SelectMany(page => _ticketCited.Matches(page).Select(match => match.Value))
            .Except(tickets, StringComparer.Ordinal)
            .Select(ticket => $"{ticket} is cited and is no ticket");

        return [.. forgotten, .. repeated, .. unknown];
    }

    private static IEnumerable<string> Cited(string text) => _cited.Matches(text).SelectMany(match =>
    {
        int from = int.Parse(match.Groups["from"].Value, CultureInfo.InvariantCulture);
        int to = match.Groups["to"].Success
            ? int.Parse(match.Groups["to"].Value, CultureInfo.InvariantCulture)
            : from;

        return Enumerable.Range(from, to - from + 1).Select(number => $"{match.Groups["prefix"].Value}{number:00}");
    });
}
