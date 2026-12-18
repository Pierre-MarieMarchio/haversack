using Haversack.Tools.Pm;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Pm;

/// <summary>
/// A gate that refuses a missing report tells the author which agent writes it and which skill gives its form: both must
/// exist, or the refusal sends the author to a file that is not there.
/// </summary>
public sealed class RequirementFilesTests
{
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
}
