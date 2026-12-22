using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class FolderOriginNamesTests
{
    [Fact]
    public void TheMaximumLength_IsThatOfTheColumn() => FolderOriginNames.MaxLength.ShouldBe(20);

    [Theory]
    [InlineData(FolderOrigin.Characters, "CHARACTERS")]
    [InlineData(FolderOrigin.Players, "PLAYERS")]
    [InlineData(FolderOrigin.Scenarios, "SCENARIOS")]
    [InlineData(FolderOrigin.Notes, "NOTES")]
    [InlineData(FolderOrigin.Unsorted, "UNSORTED")]
    public void EachOrigin_IsWrittenAndReadUnderOneName(FolderOrigin origin, string name)
    {
        FolderOriginNames.Of(origin).ShouldBe(name);
        FolderOriginNames.Parse(name).ShouldBe(origin);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Notes")]
    [InlineData(" NOTES ")]
    public void Parse_RefusesANameOfNoOrigin(string name) =>
        Should.Throw<DomainException>(() => FolderOriginNames.Parse(name));

    [Fact]
    public void Of_RefusesAnOriginItHasNoNameFor() =>
        Should.Throw<ArgumentOutOfRangeException>(() => FolderOriginNames.Of((FolderOrigin)42));
}
