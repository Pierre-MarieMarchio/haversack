using Haversack.Application.Features.Spaces.Configuration.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.Configuration;

public sealed class SpacesOptionsTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(1000)]
    public void MaxActiveSpaces_AtItsBounds_Passes(int value) =>
        Validate(options => options.MaxActiveSpaces = value).Succeeded.ShouldBeTrue();

    [Theory]
    [InlineData(1)]
    [InlineData(1001)]
    public void MaxActiveSpaces_PastItsBounds_NamesTheKey(int value)
    {
        var result = Validate(options => options.MaxActiveSpaces = value);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain("Spaces:MaxActiveSpaces");
    }

    [Fact]
    public void ASectionOutOfRange_StopsTheHostAtStart()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Spaces:MaxActiveSpaces"] = "1001",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddApplicationModule(configuration);

        using var provider = services.BuildServiceProvider();

        var failure = Should.Throw<Exception>(() => provider.GetRequiredService<IStartupValidator>().Validate());

        failure.ToString().ShouldContain("'Spaces:MaxActiveSpaces'");
    }

    [Fact]
    public void ASectionInRange_IsBoundFromItsConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Spaces:MaxActiveSpaces"] = "2",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddApplicationModule(configuration);

        using var provider = services.BuildServiceProvider();
        var bound = provider.GetRequiredService<IOptions<SpacesOptions>>().Value;

        bound.MaxActiveSpaces.ShouldBe(2);
    }

    private static SpacesOptions ValidOptions() =>
        new();

    private static ValidateOptionsResult Validate(Action<SpacesOptions> change)
    {
        var options = ValidOptions();
        change(options);

        return new SpacesOptionsValidator().Validate(name: null, options);
    }
}
