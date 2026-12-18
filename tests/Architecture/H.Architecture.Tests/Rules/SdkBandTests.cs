using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Haversack.Architecture.Tests.Fixtures;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

public sealed class SdkBandTests
{
    private static readonly string[] _rollForwardsAcceptingLaterBands = ["latestFeature", "latestMinor", "latestMajor"];

    private static readonly Regex _firstBandThatRunsTheCommands = new(
        @"^10\.0\.300$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    [Fact]
    public void GlobalJson_AcceptsEveryBandFromTheFirstThatRunsTheProjectsCommands()
    {
        JsonNode? sdk = JsonNode.Parse(File.ReadAllText(Path.Combine(ProjectReferenceGraph.RepositoryRoot, "global.json")))?["sdk"];

        string? version = sdk?["version"]?.GetValue<string>();
        string? rollForward = sdk?["rollForward"]?.GetValue<string>();
        bool? allowPrerelease = sdk?["allowPrerelease"]?.GetValue<bool>();

        (version is not null && _firstBandThatRunsTheCommands.IsMatch(version)).ShouldBeTrue(
            $"global.json requires SDK '{version}': `dotnet cleanarch pm` includes its files with #:include, which a .NET 10 "
            + "single-file app knows from the 3xx band on, so a lower floor accepts an SDK that cannot run it, and a higher one "
            + "refuses bands that can. Write 10.0.300; on another major, measure the first band that runs the commands again.");

        _rollForwardsAcceptingLaterBands.ShouldContain(
            rollForward,
            $"global.json rolls forward with '{rollForward ?? "nothing"}': patch and latestPatch refuse every other band of the major, "
            + "and an absent value means patch. Write latestFeature, so a machine on any later band of the major builds the project.");

        allowPrerelease.ShouldBe(
            false,
            "global.json must set allowPrerelease to false: an absent value lets the SDK pick a preview over the release a machine installed.");
    }
}
