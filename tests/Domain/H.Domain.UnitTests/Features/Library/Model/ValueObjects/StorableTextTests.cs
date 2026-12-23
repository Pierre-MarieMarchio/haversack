using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class StorableTextTests
{
    private const char _highSurrogate = '\ud83c';

    private const char _lowSurrogate = '\udf32';

    [Theory]
    [InlineData("")]
    [InlineData("Forêt d’été")]
    [InlineData("Alpha 🌲")]
    public void OrdinaryText_IsAccepted(string text) => StorableText.Accepts(text).ShouldBeTrue();

    [Fact]
    public void TheNullCharacter_IsRefused() => StorableText.Accepts("a\0b").ShouldBeFalse();

    // Attribute arguments are stored as UTF-8, which cannot hold half a surrogate pair.
    [Fact]
    public void HalfASurrogatePair_IsRefused()
    {
        StorableText.Accepts($"a{_highSurrogate}b").ShouldBeFalse();
        StorableText.Accepts($"a{_lowSurrogate}b").ShouldBeFalse();
        StorableText.Accepts($"a{_highSurrogate}").ShouldBeFalse();
        StorableText.Accepts($"{_lowSurrogate}{_highSurrogate}").ShouldBeFalse();
        StorableText.Accepts($"{_highSurrogate}{_lowSurrogate}").ShouldBeTrue();
    }
}
