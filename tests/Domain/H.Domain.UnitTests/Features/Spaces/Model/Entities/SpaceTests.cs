using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.Events;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Spaces.Model.Entities;

public sealed class SpaceTests
{
    private static readonly UserId _ownerId = UserId.Create(Guid.CreateVersion7());

    private static readonly DateTimeOffset _now = new(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheTextLimits_AreThoseOfTheRules()
    {
        Space.NameMaxLength.ShouldBe(100);
        Space.DescriptionMaxLength.ShouldBe(1_000);
        Space.GameSystemMaxLength.ShouldBe(100);
    }

    [Fact]
    public void Create_KeepsEveryField_WithItsTextsTrimmed()
    {
        var space = Create("  Alpha  ", "  Some text  ", "  Beta  ");

        space.Id.ShouldNotBe(Guid.Empty);
        space.OwnerId.ShouldBe(_ownerId);
        space.Name.ShouldBe("Alpha");
        space.Description.ShouldBe("Some text");
        space.GameSystem.ShouldBe("Beta");
    }

    [Theory]
    [InlineData(SpaceType.Campaign)]
    [InlineData(SpaceType.OneShot)]
    public void Create_KeepsTheType(SpaceType type) =>
        Space.Create(_ownerId, type, new SpaceContent("Alpha", null, null), _now).Type.ShouldBe(type);

    [Fact]
    public void Create_AcceptsASpaceWithItsNameAlone()
    {
        var space = Create("Alpha", null, null);

        space.Description.ShouldBeNull();
        space.GameSystem.ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_LeavesABlankDescriptionOut(string blank) =>
        Create("Alpha", blank, null).Description.ShouldBeNull();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_LeavesABlankGameSystemOut(string blank) =>
        Create("Alpha", null, blank).GameSystem.ShouldBeNull();

    [Fact]
    public void Create_AcceptsEveryTextAtItsLimitOnceTrimmed()
    {
        string name = new('a', Space.NameMaxLength);
        string description = new('b', Space.DescriptionMaxLength);
        string gameSystem = new('c', Space.GameSystemMaxLength);

        var space = Create($"  {name}  ", $"  {description}  ", $"  {gameSystem}  ");

        space.Name.ShouldBe(name);
        space.Description.ShouldBe(description);
        space.GameSystem.ShouldBe(gameSystem);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_RefusesASpaceWithoutAName(string? name) =>
        Should.Throw<DomainException>(() => Create(name!, null, null));

    [Fact]
    public void Create_RefusesNameOverTheLimit() =>
        Should.Throw<DomainException>(() => Create(new string('a', Space.NameMaxLength + 1), null, null));

    [Fact]
    public void Create_RefusesDescriptionOverTheLimit() =>
        Should.Throw<DomainException>(() => Create("Alpha", new string('a', Space.DescriptionMaxLength + 1), null));

    [Fact]
    public void Create_RefusesGameSystemOverTheLimit() =>
        Should.Throw<DomainException>(() => Create("Alpha", null, new string('a', Space.GameSystemMaxLength + 1)));

    [Fact]
    public void Create_AnnouncesTheSpace_AtTheTimeItWasGiven()
    {
        var space = Create("Alpha", null, null);

        space.DomainEvents.ShouldBe([new SpaceCreatedDomainEvent(space.Id, _now)]);
    }

    [Fact]
    public void Rehydrate_AnnouncesNothing() =>
        Space.Rehydrate(Guid.CreateVersion7(), _ownerId, SpaceType.Campaign, new SpaceContent("Alpha", null, null))
            .DomainEvents.ShouldBeEmpty();

    [Fact]
    public void Rehydrate_KeepsWhatWasStored_EvenOverTheCurrentLimit()
    {
        string stored = new('a', Space.NameMaxLength + 1);

        var space = Space.Rehydrate(Guid.CreateVersion7(), _ownerId, SpaceType.Campaign, new SpaceContent(stored, null, null));

        space.Name.ShouldBe(stored);
    }

    [Fact]
    public void Rehydrate_RefusesAnEmptyId() =>
        Should.Throw<DomainException>(
            () => Space.Rehydrate(Guid.Empty, _ownerId, SpaceType.Campaign, new SpaceContent("Alpha", null, null)));

    private static Space Create(string name, string? description, string? gameSystem) =>
        Space.Create(_ownerId, SpaceType.Campaign, new SpaceContent(name, description, gameSystem), _now);
}
