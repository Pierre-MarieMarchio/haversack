using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class BlockTypeNamesTests
{
    [Fact]
    public void ATextBlock_IsStoredAsText() => BlockTypeNames.Of(BlockType.Text).ShouldBe("TEXT");

    [Fact]
    public void EveryBlockType_IsReadBackFromItsName() =>
        Enum.GetValues<BlockType>().ShouldAllBe(type => BlockTypeNames.Parse(BlockTypeNames.Of(type)) == type);

    [Fact]
    public void EveryName_FitsTheStoredLength() =>
        Enum.GetValues<BlockType>().ShouldAllBe(type => BlockTypeNames.Of(type).Length <= BlockTypeNames.MaxLength);

    [Fact]
    public void AnUnknownName_IsRefused() => Should.Throw<DomainException>(() => BlockTypeNames.Parse("IMAGE"));
}
