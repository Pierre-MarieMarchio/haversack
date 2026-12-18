using System.Text.RegularExpressions;
using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// A gate that refuses a missing report tells the author which agent writes it and which skill gives its form: both must
/// exist, or the refusal sends the author to a file that is not there.
/// </summary>
public sealed partial class RequirementFilesTests
{
    private const string _methodPage = "docs/guides/travailler-avec-des-agents.md";

    [Fact]
    public void EveryRequirement_NamesAnAgentAndASkillThatExist_AndTheAgentCitesTheSkill()
    {
        Requirement.All.ShouldNotBeEmpty();

        string[] broken =
            [.. Requirement.All.SelectMany(required =>
            {
                var agent = Path.Combine(".claude", "agents", $"{required.Agent}.md");
                var skill = Path.Combine(".claude", "skills", required.Skill, "SKILL.md");

                if (!File.Exists(Path.Combine(Repository.Root, agent)))
                {
                    return [$"{required.Name}: the agent `{required.Agent}` has no file {agent}"];
                }

                if (!File.Exists(Path.Combine(Repository.Root, skill)))
                {
                    return [$"{required.Name}: the skill `{required.Skill}` has no file {skill}"];
                }

                return File.ReadAllText(Path.Combine(Repository.Root, agent)).Contains(skill.Replace('\\', '/'), StringComparison.Ordinal)
                    ? Array.Empty<string>()
                    : [$"{required.Name}: {agent} does not cite {skill}"];
            })];

        broken.ShouldBeEmpty("A gate names the agent and the skill that write a report: a name without its file leaves the refusal pointing nowhere.");
    }

    [Fact]
    public void TheRowOfEachAgent_NamesTheGateThatWaitsForItsReport_AndNoOther()
    {
        Dictionary<string, string> rows = ReadAgentRows(File.ReadAllText(Path.Combine(Repository.Root, _methodPage)));
        string[] required = [.. Requirement.All.Select(requirement => requirement.Agent)];

        string[] wrong =
            [.. rows.SelectMany(row =>
            {
                string[] named = [.. GateNamed().Matches(row.Value).Select(match => match.Groups["step"].Value).Distinct(StringComparer.Ordinal)];
                string[] waiting = [.. Requirement.All.Where(requirement => requirement.Agent == row.Key).Select(requirement => requirement.Step).Distinct(StringComparer.Ordinal)];

                return named.Order(StringComparer.Ordinal).SequenceEqual(waiting.Order(StringComparer.Ordinal))
                    ? Array.Empty<string>()
                    : [$"{row.Key}: its row names the gates [{string.Join(", ", named)}], and the gates that wait for its report are [{string.Join(", ", waiting)}]"];
            })];

        required.Except(rows.Keys).ShouldBeEmpty("every agent that a gate waits for has its row in the table of the agents; a scan without it is broken.");
        rows.Keys.Except(required).ShouldNotBeEmpty("some agent is waited for by no gate; a scan that finds none is broken.");
        wrong.ShouldBeEmpty($"The table of the agents in {_methodPage} says which gate waits for the report of an agent: it must be the one that `Requirement.All` names.");
    }

    private static Dictionary<string, string> ReadAgentRows(string page)
    {
        string[] lines = [.. page.ReplaceLineEndings("\n").Split('\n')];
        int header = Array.FindIndex(lines, line => line.StartsWith('|') && Cells(line) is ["Agent", ..] columns && columns.Contains("Rend, et où"));
        header.ShouldBeGreaterThanOrEqualTo(0, $"{_methodPage} has no table of agents, with the columns Agent and Rend, et où.");

        int returned = Array.IndexOf(Cells(lines[header]), "Rend, et où");

        return lines.Skip(header + 2).TakeWhile(line => line.StartsWith('|')).Select(Cells).ToDictionary(cells => cells[0].Trim('`'), cells => cells[returned]);
    }

    private static string[] Cells(string row) => [.. row.Trim().Trim('|').Split('|').Select(cell => cell.Trim())];

    [GeneratedRegex(@"pm gate (?<step>\w+)")]
    private static partial Regex GateNamed();
}
