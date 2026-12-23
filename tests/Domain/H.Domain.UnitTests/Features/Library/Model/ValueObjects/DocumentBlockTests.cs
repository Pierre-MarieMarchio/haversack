using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class DocumentBlockTests
{
    [Theory]
    [InlineData(524_288, true)]
    [InlineData(524_289, false)]
    public void TheBlocksOfADocument_HoldAMebibyteTogether_CountedInUtf8Bytes(int secondBlockBytes, bool fit) =>
        DocumentBlock.FitInOneDocument([BlockOfBytes(524_288), BlockOfBytes(secondBlockBytes)]).ShouldBe(fit);

    // Two bytes each in UTF-8: a count of characters would let twice the limit through.
    private static DocumentBlock BlockOfBytes(int bytes) =>
        new(BlockType.Text, new BlockContent(new string('é', bytes / 2) + new string('a', bytes % 2)));
}
