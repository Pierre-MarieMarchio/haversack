using System.Text.Json.Nodes;
using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// Claude Code asks before each pm command that writes to GitHub, and before none that only reads: the command that
/// writes is the one that takes <c>--dry-run</c>, and a preview written <c>pm --dry-run &lt;command&gt;</c> matches no rule.
/// </summary>
public sealed class PmPermissionTests
{
    private const string _prefix = "Bash(dotnet cleanarch pm ";

    [Fact]
    public void EachCommandThatWrites_IsAskedFor_AndNoOtherOne()
    {
        var asked = Rules("ask").Where(rule => rule.StartsWith(_prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList();

        asked.ShouldBe(
            [.. Commands.All.Where(Writes).Select(command => $"{_prefix}{command.Name} *)").Order(StringComparer.Ordinal)],
            "Each pm command that takes --dry-run writes to GitHub and is asked for; a command that only reads is not.");
    }

    [Fact]
    public void APreviewWrittenBeforeItsCommand_MatchesNoRule() =>
        Rules("ask").Concat(Rules("deny")).Where(rule => rule.StartsWith(_prefix + "--dry-run", StringComparison.Ordinal) || rule == _prefix + "*)")
            .ShouldBeEmpty();

    private static bool Writes(ICommand command) => command.Syntax.Options.Contains(Option.DryRun);

    private static IEnumerable<string> Rules(string kind) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(Repository.Root, ".claude", "settings.json")))!["permissions"]![kind]!.AsArray()
            .Select(rule => (string)rule!);
}
