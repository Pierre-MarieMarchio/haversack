using Haversack.Tools.Journeys;
using Shouldly;
using Xunit;

namespace Haversack.Tools.Tests.Journeys;

public sealed class JourneysPlanTests
{
    private const int _failed = 3;

    private static readonly IReadOnlyDictionary<string, string> _suiteStack = SuiteStack.Environment(Repository.Root);

    private static JourneysPlan APlan(IReadOnlyDictionary<string, string>? defined = null, params string[] options) =>
        new(Repository.Root, defined ?? new Dictionary<string, string>(), options);

    [Fact]
    public void EveryStepRun_ReachesTheSuitesStack()
    {
        var plan = APlan();
        List<Step> run = [];

        plan.Run(step =>
        {
            run.Add(step);
            return step == plan.Play ? _failed : 0;
        });

        run.Count.ShouldBe(4, "a failed journey runs every step: start, play, logs, remove.");
        foreach (var step in run)
        {
            _suiteStack.Where(variable => !step.Environment.TryGetValue(variable.Key, out string? value) || value != variable.Value)
                .Select(variable => variable.Key)
                .ShouldBeEmpty($"\"{step}\" runs against the journeys' stack, which these variables move off the development stack's.");
        }
    }

    [Fact]
    public void AGreenRun_StartsPlaysAndRemoves()
    {
        var plan = APlan();
        List<Step> run = [];

        plan.Run(step => { run.Add(step); return 0; }).ShouldBe(0);

        run.ShouldBe([plan.Start, plan.Play, plan.Remove]);
    }

    [Fact]
    public void AFailedJourney_PrintsTheStacksLogs_ThenRemovesIt_AndAnswersItsCode()
    {
        var plan = APlan();
        List<Step> run = [];

        plan.Run(step => { run.Add(step); return step == plan.Play ? _failed : 0; }).ShouldBe(_failed);

        run.ShouldBe([plan.Start, plan.Play, plan.Logs, plan.Remove]);
    }

    [Fact]
    public void AStackThatDoesNotStart_IsRemoved_AndNoJourneyPlays()
    {
        var plan = APlan();
        List<Step> run = [];

        plan.Run(step => { run.Add(step); return step == plan.Start ? _failed : 0; }).ShouldBe(_failed);

        run.ShouldBe([plan.Start, plan.Remove]);
    }

    [Fact]
    public void AStepThatThrows_StillRemovesTheStack()
    {
        var plan = APlan();
        List<Step> run = [];

        Should.Throw<InvalidOperationException>(() => plan.Run(step =>
        {
            run.Add(step);
            return step == plan.Play ? throw new InvalidOperationException("pnpm did not start.") : 0;
        }));

        run.ShouldBe([plan.Start, plan.Play, plan.Remove]);
    }

    [Fact]
    public void TheStepsThatNameAStack_NameTheSuitesProjectAndFile_NotTheDevelopmentStacks()
    {
        var plan = APlan();

        plan.Logs.Arguments.ShouldContain("logs");
        plan.Remove.Arguments.ShouldContain("down");
        foreach (var step in new[] { plan.Logs, plan.Remove })
        {
            step.Arguments.ShouldContain(JourneysPlan.StackProject);
            string.Join(' ', step.Arguments).ShouldContain($"--env-file {JourneysPlan.StackFile}");
        }

        plan.Remove.Arguments.ShouldContain("--volumes");
        JourneysPlan.StackProject.ShouldNotBe("haversack", "removing the stack with its volumes would remove the development stack's data.");
    }

    [Fact]
    public void TheStacksFile_IsTheExampleEndToEndStartsItsStackFrom()
    {
        JourneysPlan.StackFile.ShouldBe(".env.example", "`end-to-end` starts its stack from .env.example, and the moved values start from it too.");
        File.Exists(Path.Combine(Repository.Root, JourneysPlan.StackFile)).ShouldBeTrue();
    }

    [Fact]
    public void AStep_StartsItsProcessInItsFolder_WithItsVariablesOverTheInheritedOnes()
    {
        var step = new Step("pnpm", ["--filter", "*browser-journeys", "journeys"], "src/Web", new Dictionary<string, string> { ["PATH"] = "/suite" });

        var start = step.ToStartInfo();

        start.FileName.ShouldBe("pnpm");
        start.ArgumentList.ShouldBe(["--filter", "*browser-journeys", "journeys"]);
        start.WorkingDirectory.ShouldBe("src/Web");
        start.Environment["PATH"].ShouldBe("/suite");
    }

    [Fact]
    public void TheVariablesTheEnvironmentDefines_AreReadByName()
    {
        var environment = new System.Collections.Hashtable { ["API_HOST_PORT"] = "7000", ["EMPTY"] = null, ["web_app_host_port"] = "4300" };

        var defined = JourneysPlan.Defined(environment);

        defined.OrderBy(variable => variable.Key, StringComparer.Ordinal)
            .ShouldBe([new("API_HOST_PORT", "7000"), new("EMPTY", ""), new("web_app_host_port", "4300")]);
        defined.ContainsKey("WEB_APP_HOST_PORT").ShouldBeFalse("a variable's name keeps its case on Linux, where the stack runs.");
    }

    [Fact]
    public void TheJourneys_ReadTheStacksFile_FromTheWebWorkspace()
    {
        var plan = APlan();

        plan.Play.Folder.ShouldBe("src/Web");
        plan.Play.Environment["SMOKE_ENV_FILE"].ShouldBe(JourneysPlan.StackFile);
    }

    [Fact]
    public void TheStackAndTheJourneys_HaveTheSignInLimitRaised()
    {
        var plan = APlan();

        plan.Start.Environment["RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT"].ShouldBe(JourneysPlan.RaisedSignInLimit);
        plan.Play.Environment["RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT"].ShouldBe(JourneysPlan.RaisedSignInLimit);
        int.Parse(JourneysPlan.RaisedSignInLimit, System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBeGreaterThan(10, "the stack's own limit is ten sign-ins a minute, which a handful of journeys exhausts.");
    }

    [Fact]
    public void TheStackAndTheJourneys_HaveTheGlobalLimitRaised()
    {
        var plan = APlan();

        plan.Start.Environment.ShouldContainKeyAndValue("RATE_LIMITING_GLOBAL_PERMIT_LIMIT", JourneysPlan.RaisedGlobalLimit);
        plan.Play.Environment.ShouldContainKeyAndValue("RATE_LIMITING_GLOBAL_PERMIT_LIMIT", JourneysPlan.RaisedGlobalLimit);
        int.Parse(JourneysPlan.RaisedGlobalLimit, System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBeGreaterThan(300, "the stack's own limit is 300 requests a minute, which a full run of the journeys comes close to.");
    }

    [Theory]
    [InlineData("RateLimiting__AuthenticationPermitLimit: ${RATE_LIMITING_AUTHENTICATION_PERMIT_LIMIT:-10}")]
    [InlineData("RateLimiting__GlobalPermitLimit: ${RATE_LIMITING_GLOBAL_PERMIT_LIMIT:-300}")]
    public void TheApi_ReadsEachRaisedLimit_FromTheVariableTheJourneysSet(string setting)
    {
        string key = setting[..(setting.IndexOf(':', StringComparison.Ordinal) + 1)];

        File.ReadLines(Path.Combine(Repository.Root, "docker-compose.yml"))
            .Select(line => line.Trim())
            .Where(line => line.StartsWith(key, StringComparison.Ordinal))
            .ShouldBe(
                [setting],
                "a limit the journeys raise reaches the API only through this line: without it, or with a fixed value, their stack keeps the API's own limit.");
    }

    [Fact]
    public void AVariableTheEnvironmentAlreadyDefines_IsLeftToIt()
    {
        var plan = APlan(new Dictionary<string, string> { ["STACK_BACKEND_SUBNET"] = "10.99.0.0/24" });

        plan.Start.Environment.ShouldNotContainKey("STACK_BACKEND_SUBNET");
        plan.Start.Environment.ShouldContainKey("API_HOST_PORT");
    }

    [Fact]
    public void TheOptionsGiven_GoToEndToEnd() =>
        APlan(null, "--wait-timeout", "600").Start.Arguments
            .ShouldBe(["cleanarch", "end-to-end", "--keep-stack", "--wait-timeout", "600"]);
}
