using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Ports.SpaceQueries;
using Haversack.Application.Features.Spaces.UseCases.Queries.GetSpaces;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Spaces.UseCases.Queries.GetSpaces;

public sealed class GetSpacesTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceQueries _queries = Substitute.For<ISpaceQueries>();

    public GetSpacesTests() =>
        _queries.GetForOwnerAsync(
                Arg.Any<UserId>(),
                Arg.Any<FeaturePageRequest<SpaceFilter>>(),
                Arg.Any<CancellationToken>())
            .Returns(PagedResult.Offset<SpaceSummaryDto>([], 1, 20, 0));

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var result = await UseCaseFor(StubCurrentUser.Anonymous)
            .Handle(APageOf(1, 20), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task ThePage_IsAlwaysScopedToTheCaller()
    {
        await UseCase().Handle(APageOf(1, 20), TestToken);

        await _queries.Received(1).GetForOwnerAsync(
            _callerId, Arg.Any<FeaturePageRequest<SpaceFilter>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnUnwhitelistedSortField_IsRefusedBeforeAnythingIsQueried()
    {
        var query = new GetSpacesQuery(null, null, null, null, "name");

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("sort.invalid");
        await _queries.DidNotReceive().GetForOwnerAsync(
            Arg.Any<UserId>(), Arg.Any<FeaturePageRequest<SpaceFilter>>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(1, 101)]
    [InlineData(0, 20)]
    public async Task APageOutsideTheBounds_IsRefused(int page, int pageSize)
    {
        var result = await UseCase().Handle(APageOf(page, pageSize), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("paging.invalid");
    }

    [Fact]
    public async Task CursorPaging_IsRefused()
    {
        var query = new GetSpacesQuery("cursor", null, null, null, null);

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("cursor.invalid");
    }

    private static GetSpacesQuery APageOf(int page, int pageSize) => new(null, page, pageSize, null, null);

    private GetSpacesQueryHandler UseCase() => UseCaseFor(StubCurrentUser.WithId(_callerId));

    private GetSpacesQueryHandler UseCaseFor(ICurrentUser currentUser) => new(_queries, currentUser);
}
