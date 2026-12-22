using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.Features.Spaces.Ports.SpaceQueries;
using Haversack.Application.Features.Spaces.UseCases.Queries.GetSpace;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.UseCases.Queries.GetSpace;

public sealed class GetSpaceTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceAccess _spaceAccess = Substitute.For<ISpaceAccess>();
    private readonly ISpaceQueries _queries = Substitute.For<ISpaceQueries>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var result = await new GetSpaceQueryHandler(_spaceAccess, _queries, StubCurrentUser.Anonymous)
            .Handle(new GetSpaceQuery(Guid.CreateVersion7()), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _spaceAccess.DidNotReceive().FindAsync(Arg.Any<UserId>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _queries.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ASpaceTheCallerHasNoAccessTo_IsNotFound_ThoughTheReadWouldReturnIt()
    {
        var spaceId = Guid.CreateVersion7();
        _spaceAccess.FindAsync(_callerId, spaceId, Arg.Any<CancellationToken>()).Returns((SpaceGrant?)null);
        _queries.GetAsync(spaceId, Arg.Any<CancellationToken>()).Returns(ASpace(spaceId));

        var result = await new GetSpaceQueryHandler(_spaceAccess, _queries, StubCurrentUser.WithId(_callerId))
            .Handle(new GetSpaceQuery(spaceId), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
    }

    [Fact]
    public async Task ASpaceGoneSinceTheAccessWasGranted_IsNotFound()
    {
        var spaceId = Guid.CreateVersion7();
        _spaceAccess.FindAsync(_callerId, spaceId, Arg.Any<CancellationToken>()).Returns(new SpaceGrant(SpaceRole.Owner));
        _queries.GetAsync(spaceId, Arg.Any<CancellationToken>()).Returns((Versioned<SpaceDto>?)null);

        var result = await new GetSpaceQueryHandler(_spaceAccess, _queries, StubCurrentUser.WithId(_callerId))
            .Handle(new GetSpaceQuery(spaceId), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
    }

    private static Versioned<SpaceDto> ASpace(Guid spaceId) => new(
        new SpaceDto(spaceId, "Alpha", null, null, SpaceType.Campaign, DateTimeOffset.UnixEpoch, null),
        1u);
}
