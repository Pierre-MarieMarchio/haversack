using Haversack.Application.Features.Spaces.Model.Policies;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.Model.Policies;

public sealed class SpaceLimitPolicyTests
{
    [Fact]
    public void BelowTheLimit_ThereIsRoom() =>
        SpaceLimitPolicy.EnsureRoomFor(2, 3).IsSuccess.ShouldBeTrue();

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public void AtTheLimitOrAboveIt_ThereIsNoRoom(int active)
    {
        var room = SpaceLimitPolicy.EnsureRoomFor(active, 3);

        room.IsFailure.ShouldBeTrue();
        room.Error!.Code.ShouldBe("space.limitReached");
    }
}
