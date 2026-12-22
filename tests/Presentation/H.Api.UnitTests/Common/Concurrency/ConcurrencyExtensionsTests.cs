using Haversack.Api.Common.Concurrency;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace Haversack.Api.UnitTests.Common.Concurrency;

public sealed class ConcurrencyExtensionsTests
{
    [Fact]
    public void TheOptions_RequireIfMatch_WhenNothingIsConfigured() =>
        ResolveOptions([]).IfMatch.ShouldBe(IfMatchRequirement.Required);

    [Fact]
    public void TheOptions_LetIfMatchBeLeftOut_WhenConfiguredOptional()
    {
        var options = ResolveOptions(new()
        {
            [$"{ConcurrencyOptions.SectionName}:{nameof(ConcurrencyOptions.IfMatch)}"] =
                nameof(IfMatchRequirement.Optional),
        });

        options.IfMatch.ShouldBe(
            IfMatchRequirement.Optional,
            "the setting is the only way left to accept a write without If-Match.");
    }

    private static ConcurrencyOptions ResolveOptions(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var services = new ServiceCollection();
        services.AddApiConcurrency(configuration);

        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IOptions<ConcurrencyOptions>>().Value;
    }
}
