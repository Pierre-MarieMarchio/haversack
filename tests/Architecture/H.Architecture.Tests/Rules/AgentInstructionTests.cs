using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// What Claude Code alone reads of <c>.claude/</c>: the name of each skill and the hook scripts of its settings. The
/// paths and the commands the skills and agent definitions cite are read by <c>DocumentationCitationTests</c>, with
/// every other page.
/// </summary>
public sealed partial class AgentInstructionTests
{
    private static string Root => ProjectReferenceGraph.RepositoryRoot;

    private static string Skills => Path.Combine(Root, ".claude", "skills");

    [Fact]
    public void EverySkill_IsNamedAfterItsFolder()
    {
        string[] skills = [.. Directory.EnumerateDirectories(Skills).Select(folder => Path.GetFileName(folder))];
        skills.ShouldNotBeEmpty();

        string[] broken =
            [.. skills.Where(skill => !IsNamed(skill)).Select(skill => $"{skill}: its SKILL.md does not start with `name: {skill}`")];

        broken.ShouldBeEmpty("Claude Code finds a skill by the name its SKILL.md gives, and another tool by its folder: the two must agree.");
    }

    [Fact]
    public void EveryHookOfTheSettings_RunsAScriptThatExists()
    {
        string settings = File.ReadAllText(Path.Combine(Root, ".claude", "settings.json"));

        string[] missing = [.. HookScript().Matches(settings).Select(match => match.Value).Where(path => !File.Exists(Path.Combine(Root, path)))];

        missing.ShouldBeEmpty("The settings of Claude Code run a hook script that does not exist: the hook fails at each turn.");
    }

    [Fact]
    public void TheHookMatcher_IsSensitive() =>
        HookScript().Match("\"command\": \"\\\"$CLAUDE_PROJECT_DIR\\\"/.claude/hooks/check-change.sh\"").Value
            .ShouldBe(".claude/hooks/check-change.sh");

    private static bool IsNamed(string skill)
    {
        string file = Path.Combine(Skills, skill, "SKILL.md");

        return File.Exists(file) && File.ReadLines(file).Take(2).SequenceEqual(["---", $"name: {skill}"]);
    }

    [GeneratedRegex(@"\.claude/hooks/[\w.\-]+")]
    private static partial Regex HookScript();
}
