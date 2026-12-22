using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Spaces.Model.ValueObjects;

public sealed class SpaceTypeNamesTests
{
    [Fact]
    public void TheMaximumLength_IsThatOfTheColumn() => SpaceTypeNames.MaxLength.ShouldBe(20);

    [Theory]
    [InlineData(SpaceType.Campaign, "CAMPAIGN")]
    [InlineData(SpaceType.OneShot, "ONE_SHOT")]
    public void EachType_IsWrittenAndReadUnderOneName(SpaceType type, string name)
    {
        SpaceTypeNames.Of(type).ShouldBe(name);
        SpaceTypeNames.Find(name).ShouldBe(type);
        SpaceTypeNames.Parse(name).ShouldBe(type);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("PERSONAL")]
    [InlineData("Campaign")]
    [InlineData(" CAMPAIGN ")]
    public void AnyOtherName_IsNoType(string? name) => SpaceTypeNames.Find(name).ShouldBeNull();

    [Fact]
    public void Parse_RefusesANameOfNoType() =>
        Should.Throw<DomainException>(() => SpaceTypeNames.Parse("PERSONAL"));

    [Fact]
    public void Of_RefusesATypeItHasNoNameFor() =>
        Should.Throw<ArgumentOutOfRangeException>(() => SpaceTypeNames.Of((SpaceType)42));
}
