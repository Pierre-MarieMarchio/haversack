using System.Text.RegularExpressions;
using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// The skills, the agents and the pages tell an agent which <c>pm</c> command to run, word for word: a command or an
/// option renamed since leaves an instruction that fails once followed, and no other test reads them against the
/// commands themselves. A skill may write the command short, as <c>pm next</c>.
/// </summary>
public sealed partial class PmCitationTests
{
    private const string _dryRun = "--dry-run";

    [Fact]
    public void EveryPmCommandAnInstructionCites_IsOneOfTheCommand_WithItsOptions()
    {
        var cited = Instructions()
            .SelectMany(file => Cited(File.ReadAllText(file)).Select(line => (File: Path.GetRelativePath(Repository.Root, file), Line: line)))
            .ToList();
        cited.ShouldContain(one => one.File.EndsWith("SKILL.md", StringComparison.Ordinal), "No skill citing pm was read: the test would hold nothing.");

        cited.Where(one => Unknown(one.Line).Count > 0)
            .Select(one => $"{one.File}: `pm {one.Line}` ({string.Join(", ", Unknown(one.Line))})")
            .ShouldBeEmpty("An instruction cites a command or an option of dotnet cleanarch pm that it does not have.");
    }

    [Theory]
    [InlineData("gate pr --small-fix")]
    [InlineData("gate code T12")]
    [InlineData("--dry-run create --title <title> …")]
    [InlineData("set T<n> --size <S|M> --status Ready")]
    [InlineData("<commande> --help")]
    [InlineData("--help")]
    public void AKnownCommand_WithItsOptions_IsKnown(string line) => Unknown(line).ShouldBeEmpty();

    [Theory]
    [InlineData("frame T12", "frame")]
    [InlineData("start T12 --force", "--force")]
    [InlineData("gate push", "push")]
    [InlineData("--dry-run gate code", _dryRun)]
    [InlineData("show T12 --size=M", "--size=M")]
    public void AnUnknownCommand_Option_OrStep_IsSeen(string line, string unknown) => Unknown(line).ShouldBe([unknown]);

    [Fact]
    public void BothFormsOfTheCommand_AreRead_AndTheSkillsNameIsNot() =>
        Cited("Run `dotnet cleanarch pm gate code`, then `pm show T3`; `/pm start T3` and `dotnet cleanarch pm` are no command.")
            .ShouldBe(["gate code", "show T3"]);

    private static IEnumerable<string> Instructions()
    {
        string[] rootFiles = ["AGENTS.md", "CONTRIBUTING.md", Path.Combine("src", "Web", "AGENTS.md")];
        var plans = Path.Combine(Repository.Root, "docs", "plans") + Path.DirectorySeparatorChar;
        return rootFiles.Select(file => Path.Combine(Repository.Root, file)).Where(File.Exists)
            .Concat(new[] { Path.Combine(".claude", "skills"), Path.Combine(".claude", "agents"), "docs" }
                .Select(folder => Path.Combine(Repository.Root, folder))
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories)))
            .Where(file => !file.StartsWith(plans, StringComparison.Ordinal));
    }

    private static IEnumerable<string> Cited(string text) => CitedCommand().Matches(text).Select(match => match.Groups["line"].Value);

    /// <summary>The words of a cited command line that <c>pm</c> does not know: its command, its step, its options.</summary>
    private static List<string> Unknown(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        var dryRunFirst = words[0] == _dryRun;
        var named = words[dryRunFirst ? 1 : 0];
        if (named == "--help" || named.StartsWith('<'))
        {
            return [];
        }

        var command = Commands.All.FirstOrDefault(c => c.Name == named);
        if (command is null)
        {
            return [named];
        }

        var options = command.Syntax.Options.Select(option => "--" + option.Name).Append("--help").ToHashSet(StringComparer.Ordinal);
        var unknown = new List<string>();
        if (dryRunFirst && !options.Contains(_dryRun))
        {
            unknown.Add(_dryRun);
        }

        var rest = words.Skip(dryRunFirst ? 2 : 1).ToList();
        if (command.Syntax.Positionals is [{ Choices: { Count: > 0 } steps }, ..] && rest is [var step, ..] && !step.StartsWith('<') && !steps.Contains(step))
        {
            unknown.Add(step);
        }

        unknown.AddRange(rest.Where(word => word.StartsWith("--", StringComparison.Ordinal) && !options.Contains(word)));
        return unknown;
    }

    [GeneratedRegex(@"`(?:dotnet cleanarch )?pm (?<line>[^`\r\n]+)`")]
    private static partial Regex CitedCommand();
}
