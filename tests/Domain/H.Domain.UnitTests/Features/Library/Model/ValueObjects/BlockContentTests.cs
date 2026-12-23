using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class BlockContentTests
{
    [Fact]
    public void TheSize_IsCountedInUtf8Bytes() => new BlockContent("\"é🌲\"").SizeInBytes.ShouldBe(8);
}
