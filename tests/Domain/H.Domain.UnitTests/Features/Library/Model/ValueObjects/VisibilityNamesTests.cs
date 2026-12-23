using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class VisibilityNamesTests
{
    [Fact]
    public void TheMaximumLength_IsThatOfTheColumn() => VisibilityNames.MaxLength.ShouldBe(20);

    [Fact]
    public void GmOnly_IsWrittenAndReadUnderOneName()
    {
        VisibilityNames.Of(Visibility.GmOnly).ShouldBe("GM_ONLY");
        VisibilityNames.Parse("GM_ONLY").ShouldBe(Visibility.GmOnly);
    }

    [Theory]
    [InlineData("")]
    [InlineData("GmOnly")]
    [InlineData(" GM_ONLY ")]
    [InlineData("PUBLIC")]
    public void Parse_RefusesANameOfNoVisibility(string name) =>
        Should.Throw<DomainException>(() => VisibilityNames.Parse(name));

    [Fact]
    public void Of_RefusesAVisibilityItHasNoNameFor() =>
        Should.Throw<ArgumentOutOfRangeException>(() => VisibilityNames.Of((Visibility)42));
}
