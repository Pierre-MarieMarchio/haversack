using Haversack.Api.Features.Library.Jobs;
using Haversack.Api.Features.Maintenance.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace Haversack.Api.UnitTests.Features.Library.Jobs;

public sealed class LibraryJobsTests
{
    [Theory]
    [InlineData("CreateMissingStarterFoldersEnabled", "missing starter folders")]
    [InlineData("EraseContentOfVanishedSpacesEnabled", "content of vanished spaces")]
    public void ASwitch_TurnsItsOwnPassOff_AndNoOther(string key, string pass)
    {
        var passes = PassesWith(new Dictionary<string, string?> { [$"Jobs:Maintenance:{key}"] = "false" });

        passes.Where(one => !one.Enabled).Select(one => one.Label).ShouldBe([pass]);
    }

    [Fact]
    public void BothPasses_RunUnlessSwitchedOff() =>
        PassesWith([]).ShouldBe(
            [("missing starter folders", true), ("content of vanished spaces", true)],
            ignoreOrder: true);

    private static List<(string Label, bool Enabled)> PassesWith(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        new LibraryJobs().Add(services, new ConfigurationBuilder().AddInMemoryCollection(settings).Build());

        using var provider = services.BuildServiceProvider();

        return [.. provider.GetServices<IMaintenanceTask>().Select(task => (task.Pass.Label, task.Enabled))];
    }
}
