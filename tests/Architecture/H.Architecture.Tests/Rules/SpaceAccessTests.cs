using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.Features.Spaces.UseCases.Commands.CreateSpace;
using Haversack.Application.Features.Spaces.UseCases.Queries.GetSpace;
using Haversack.Architecture.Tests.Composition.Probes.Features.Widgets;
using Haversack.Architecture.Tests.Fixtures;
using Haversack.Domain.Core.Common.Primitives;
using Shouldly;
using Xunit;

namespace Haversack.Architecture.Tests.Rules;

public sealed class SpaceAccessTests
{
    private static readonly (Type Message, Type Handler)[] _probes =
    [
        (typeof(ListShelvesQuery), typeof(CreateSpaceCommandHandler)),
        (typeof(ArchiveShelvesCommand), typeof(GetSpaceQueryHandler)),
        (typeof(RenameShelfCommand), typeof(CreateSpaceCommandHandler)),
        (typeof(SweepShelvesCommand), typeof(CreateSpaceCommandHandler)),
    ];

    [Fact]
    public void AMessageNamingASpace_IsHandledWithTheSpaceAccessPort()
    {
        var handled = HandledMessages();

        handled.ShouldContain(
            pair => NamesASpace(pair.Message),
            "No message carries a SpaceId. Either the property has been renamed or this discovery has stopped " +
            "working; either way the rule below would pass for nothing.");

        NamingASpaceWithoutThePort(handled).ShouldBeEmpty(
            "Who may reach a space is decided in one place (ADR 1004). The handler of each message named here " +
            "takes ISpaceAccess and asks it before reading or writing anything of that space.");
    }

    [Fact]
    public void AMessageOfAFeatureHoldingSpaceAggregates_IsHandledWithTheSpaceAccessPort() =>
        OfSpaceFeaturesWithoutThePort(ArchitectureAssemblies.Domain.GetTypes(), HandledMessages()).ShouldBeEmpty(
            "In a feature whose aggregates belong to a space, a message that names one of them reaches a space " +
            "without naming it. Its handler takes ISpaceAccess. A message with no data, such as a recurring " +
            "pass, has no caller to check.");

    [Fact]
    public void NoAggregateNamesASpaceYet_SoTheRuleOnTheirFeaturesReadsNoMessage() =>
        FeaturesHoldingSpaceAggregates(ArchitectureAssemblies.Domain.GetTypes()).ShouldBeEmpty(
            "The first aggregate carrying a SpaceId has arrived, so the rule on its feature reads something " +
            "from now on: replace this fact by a ShouldNotBeEmpty on that population inside the rule.");

    [Fact]
    public void TheRuleOnMessages_IsSensitive_AndSeesOneNamingASpaceWithoutThePort() =>
        NamingASpaceWithoutThePort(_probes).ShouldBe([typeof(ListShelvesQuery)]);

    [Fact]
    public void TheRuleOnFeatures_IsSensitive_AndSeesAMessageWithDataButNoPort()
    {
        OfSpaceFeaturesWithoutThePort([typeof(WidgetShelf)], _probes)
            .ShouldBe([typeof(ListShelvesQuery), typeof(RenameShelfCommand)], ignoreOrder: true);

        OfSpaceFeaturesWithoutThePort([], _probes).ShouldBeEmpty();
    }

    private static List<(Type Message, Type Handler)> HandledMessages() =>
        [.. UseCaseTypes.InTheApplicationLayer
            .Select(handler => (UseCaseTypes.ContractOf(handler).GetGenericArguments()[0], handler))];

    private static List<Type> NamingASpaceWithoutThePort(IEnumerable<(Type Message, Type Handler)> handled) =>
        WithoutThePort(handled.Where(pair => NamesASpace(pair.Message)));

    private static List<Type> OfSpaceFeaturesWithoutThePort(
        IEnumerable<Type> domainTypes,
        IEnumerable<(Type Message, Type Handler)> handled)
    {
        var features = FeaturesHoldingSpaceAggregates(domainTypes);

        return WithoutThePort(handled.Where(pair =>
            features.Contains(FeatureOf(pair.Message)) && CarriesData(pair.Message)));
    }

    private static HashSet<string?> FeaturesHoldingSpaceAggregates(IEnumerable<Type> domainTypes) =>
        [.. domainTypes
            .Where(type => typeof(IAggregateRoot).IsAssignableFrom(type) && NamesASpace(type))
            .Select(FeatureOf)];

    private static List<Type> WithoutThePort(IEnumerable<(Type Message, Type Handler)> handled) =>
        [.. handled
            .Where(pair => !TakesThePort(pair.Handler))
            .Select(pair => pair.Message)];

    private static bool TakesThePort(Type handler) =>
        handler.GetConstructors()
            .SelectMany(constructor => constructor.GetParameters())
            .Any(parameter => parameter.ParameterType == typeof(ISpaceAccess));

    private static bool NamesASpace(Type type) => type.GetProperty("SpaceId") is not null;

    private static bool CarriesData(Type message) => message.GetProperties().Length > 0;

    private static string? FeatureOf(Type type) =>
        type.Namespace?.Split('.').SkipWhile(segment => segment != "Features").ElementAtOrDefault(1);
}
