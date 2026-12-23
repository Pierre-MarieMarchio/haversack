using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Policies;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Model.Policies;

public sealed class SpaceDocumentLimitPolicyTests
{
    [Fact]
    public void WithOneThousandNineHundredAndNinetyNineDocuments_ThereIsRoom() =>
        SpaceDocumentLimitPolicy.EnsureRoomFor(1999).IsSuccess.ShouldBeTrue();

    [Theory]
    [InlineData(2000)]
    [InlineData(2001)]
    public void WithTwoThousandDocumentsOrMore_ThereIsNoRoom(int documents)
    {
        var room = SpaceDocumentLimitPolicy.EnsureRoomFor(documents);

        room.IsFailure.ShouldBeTrue();
        room.Error!.Code.ShouldBe("document.limitReached");
        room.Error.Type.ShouldBe(ErrorType.Conflict);
    }
}
