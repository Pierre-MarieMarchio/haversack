using Haversack.Tools.Journeys;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Journeys;

public sealed class JourneysPlanTests
{
    private static readonly IReadOnlyDictionary<string, string> _suiteStack = SuiteStack.Environment(Repository.Root);

    [Fact]
    public void EveryStep_ReachesTheSuitesStack()
    {
        var plan = new JourneysPlan(Repository.Root, new HashSet<string>(), ["--wait-timeout", "600"]);

        foreach (var step in plan.Steps)
        {
            _suiteStack.Where(variable => !step.Environment.TryGetValue(variable.Key, out string? value) || value != variable.Value)
                .Select(variable => variable.Key)
                .ShouldBeEmpty($"\"{step}\" runs against the journeys' stack, which these variables move off the development stack's.");
        }
    }

    [Fact]
    public void TheStepsThatNameAStack_NameTheSuitesProject_NotTheDevelopmentStacks()
    {
        var plan = new JourneysPlan(Repository.Root, new HashSet<string>(), []);

        plan.Logs.Arguments.ShouldContain(JourneysPlan.StackProject);
        plan.Remove.Arguments.ShouldContain(JourneysPlan.StackProject);
        plan.Remove.Arguments.ShouldContain("--volumes");
        JourneysPlan.StackProject.ShouldNotBe("haversack", "removing the stack with its volumes would remove the development stack's data.");
    }

    [Fact]
    public void AVariableTheEnvironmentAlreadyDefines_IsLeftToIt()
    {
        var plan = new JourneysPlan(Repository.Root, new HashSet<string> { "STACK_BACKEND_SUBNET" }, []);

        plan.Steps.ShouldAllBe(step => !step.Environment.ContainsKey("STACK_BACKEND_SUBNET"));
        plan.Start.Environment.ShouldContainKey("API_HOST_PORT");
    }

    [Fact]
    public void TheOptionsGiven_GoToEndToEnd()
    {
        var plan = new JourneysPlan(Repository.Root, new HashSet<string>(), ["--wait-timeout", "600"]);

        plan.Start.Arguments.ShouldBe(["cleanarch", "end-to-end", "--keep-stack", "--wait-timeout", "600"]);
    }
}
