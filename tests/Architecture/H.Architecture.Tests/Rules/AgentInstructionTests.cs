using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

/// <summary>
/// The skills and agent definitions live in folders <c>DocumentationCitationTests</c> does not read, and an agent
/// follows them word for word: a path or a command that no longer exists there sends it nowhere.
/// </summary>
public sealed partial class AgentInstructionTests
{
    private static readonly string[] _rootFiles = ["AGENTS.md", "CONTRIBUTING.md", "README.md", "SECURITY.md"];

    private static string Root => ProjectReferenceGraph.RepositoryRoot;

    private static string Skills => Path.Combine(Root, ".claude", "skills");

    [Fact]
    public void EveryPathAnAgentInstructionCites_Exists()
    {
        string[] instructions = [.. InstructionFiles()];
        instructions.ShouldNotBeEmpty("No skill and no agent definition was found: the rule would hold nothing.");

        string[] missing =
        [
            .. instructions.SelectMany(file => CitedPaths(File.ReadAllText(file))
                .Where(path => !Exists(path))
                .Select(path => $"{RepositoryTree.Relative(file)}: `{path}`")),
        ];

        missing.ShouldBeEmpty("A skill or an agent definition cites a path that does not exist, so the agent that follows it is lost.");
    }

    [Fact]
    public void EveryCommandAnAgentInstructionCites_IsACommandOfTheProjectTool()
    {
        HashSet<string> commands = ToolCommands(File.ReadAllText(Path.Combine(Root, "docs", "reference", "cli.md")));
        commands.ShouldContain("check-change", "The commands of docs/reference/cli.md were not read.");

        string[] unknown =
        [
            .. InstructionFiles().SelectMany(file => CitedCommand().Matches(File.ReadAllText(file))
                .Select(match => match.Groups["command"].Value)
                .Where(command => !commands.Contains(command))
                .Select(command => $"{RepositoryTree.Relative(file)}: `dotnet cleanarch {command}`")),
        ];

        unknown.ShouldBeEmpty("A skill or an agent definition cites a command the project tool does not have.");
    }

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

        string[] missing = [.. HookScript().Matches(settings).Select(match => match.Value).Where(path => !Exists(path))];

        missing.ShouldBeEmpty("The settings of Claude Code run a hook script that does not exist: the hook fails at each turn.");
    }

    [Fact]
    public void TheMatchers_AreSensitive()
    {
        CitedPaths("Read `docs/guides/tester.md`, `AGENTS.md`, `.claude/skills/pm/SKILL.md` and `tests/Architecture`.")
            .ShouldBe(["docs/guides/tester.md", "AGENTS.md", ".claude/skills/pm/SKILL.md", "tests/Architecture"]);
        CitedPaths("Run `pm gate code`, read `docs/plans/T<n>/brief.md` or `gh issue view <issue>`.").ShouldBeEmpty();
        CitedCommand().Match("then `dotnet cleanarch check-change`.").Groups["command"].Value.ShouldBe("check-change");
        ToolCommands("| `build` | x |\n| `dotnet cleanarch eject <command>` | x |\n| `add feature <Features>` | x |\ntext `test`")
            .ShouldBe(["build", "eject", "add"], ignoreOrder: true);
        HookScript().Match("\"command\": \"\\\"$CLAUDE_PROJECT_DIR\\\"/.claude/hooks/check-change.sh\"").Value
            .ShouldBe(".claude/hooks/check-change.sh");
    }

    private static IEnumerable<string> InstructionFiles() =>
        new[] { Skills, Path.Combine(Root, ".claude", "agents") }
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories));

    private static List<string> CitedPaths(string text) =>
        [
            .. CodeSpan().Matches(text)
                .Select(match => match.Groups["code"].Value)
                .Where(code => RootedPath().IsMatch(code) || _rootFiles.Contains(code)),
        ];

    private static HashSet<string> ToolCommands(string page) =>
        [
            .. page.Split('\n')
                .Select(line => CommandRow().Match(line))
                .Where(match => match.Success)
                .Select(match => match.Groups["command"].Value),
        ];

    private static bool IsNamed(string skill)
    {
        string file = Path.Combine(Skills, skill, "SKILL.md");

        return File.Exists(file) && File.ReadLines(file).Take(2).SequenceEqual(["---", $"name: {skill}"]);
    }

    private static bool Exists(string path)
    {
        string full = Path.Combine(Root, path);

        return File.Exists(full) || Directory.Exists(full);
    }

    [GeneratedRegex(@"`(?<code>[^`\r\n]+)`")]
    private static partial Regex CodeSpan();

    [GeneratedRegex(@"^(?:src|tests|tools|docs|conception|\.claude|\.github)/[\w\-./]+$")]
    private static partial Regex RootedPath();

    [GeneratedRegex(@"dotnet cleanarch (?<command>[a-z][a-z-]*)")]
    private static partial Regex CitedCommand();

    [GeneratedRegex(@"^\| `(?:dotnet cleanarch )?(?<command>[a-z][a-z-]*)")]
    private static partial Regex CommandRow();

    [GeneratedRegex(@"\.claude/hooks/[\w.\-]+")]
    private static partial Regex HookScript();
}
