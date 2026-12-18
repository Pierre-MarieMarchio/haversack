using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests;

/// <summary>
/// The row « Rien ne sort de la machine » of the method page names the commands Claude Code asks for before running,
/// and only them: each ask rule of <c>.claude/settings.json</c> has its code span in the row, and each git, gh, docker
/// or dotnet ef command the row names before « Il ne demande rien » has its rule.
/// </summary>
public sealed partial class AskRulesTests
{
    private static readonly string[] _guarded = ["git ", "gh ", "docker ", "dotnet ef "];

    [Fact]
    public void EachAskRule_IsNamedOnThePage()
    {
        var spans = Spans();

        string[] unnamed = [.. Rules().Where(rule => !spans.Any(span => Names(span, rule)))];

        unnamed.ShouldBeEmpty("The page says which commands Claude Code asks for: a rule it does not name surprises whoever reads it.");
    }

    [Fact]
    public void EachCommandThePageSaysIsAsked_HasItsRule()
    {
        var rules = Rules().Select(Words).ToList();

        string[] unruled = [.. Spans()
            .Where(span => _guarded.Any(head => span.StartsWith(head, StringComparison.Ordinal)))
            .Where(span => !rules.Exists(words => string.Join(' ', words).StartsWith(Placeholder().Replace(span, "").Trim(), StringComparison.Ordinal)))];

        unruled.ShouldBeEmpty("The page says Claude Code asks before these commands, and no rule of .claude/settings.json makes it ask.");
    }

    [Fact]
    public void TheReadersOfTheRow_AreSensitive()
    {
        Words("Bash(gh api *-X *)").ShouldBe(["gh", "api", "-X"]);
        Names("gh api", "Bash(gh api *)").ShouldBeTrue();
        Names("git checkout -- <chemin>", "Bash(git checkout * -- *)").ShouldBeTrue();
        Names("-X", "Bash(gh api *-X *)").ShouldBeTrue();
        Names("gh pr edit", "Bash(gh pr create *)").ShouldBeFalse();
        Spans().ShouldContain("git push");
        Spans().ShouldNotContain("rm");
    }

    /// <summary>A span names a rule when it is its command, the command followed by a placeholder, or its last word.</summary>
    private static bool Names(string span, string rule)
    {
        var words = Words(rule);
        var command = string.Join(' ', words);

        return span == command || span.StartsWith(command + " <", StringComparison.Ordinal) || span == words[^1];
    }

    private static string[] Words(string rule) =>
        [.. rule["Bash(".Length..^1].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => word.TrimStart('*')).Where(word => word.Length > 0)];

    private static List<string> Spans()
    {
        var row = File.ReadLines(Path.Combine(Repository.Root, "docs", "guides", "travailler-avec-des-agents.md"))
            .Single(line => line.StartsWith("| Rien ne sort de la machine", StringComparison.Ordinal));
        var asked = row[..row.IndexOf("Il ne demande rien", StringComparison.Ordinal)];

        return [.. CodeSpan().Matches(asked).Select(match => match.Groups[1].Value)];
    }

    private static IEnumerable<string> Rules() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(Repository.Root, ".claude", "settings.json")))!["permissions"]!["ask"]!.AsArray()
            .Select(rule => (string)rule!);

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex CodeSpan();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Placeholder();
}
