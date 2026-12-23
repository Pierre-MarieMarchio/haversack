using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Library.Ports.DocumentTitleQueries;
using Haversack.Application.Features.Search.Model.Dtos;
using Haversack.Application.Features.Search.Model.Policies;
using Haversack.Application.Features.Search.Services;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Search.Services;

public sealed class SearchServiceTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private static readonly Guid _spaceId = Guid.CreateVersion7();

    private readonly ISpaceAccess _spaceAccess = Substitute.For<ISpaceAccess>();
    private readonly IDocumentTitleQueries _titles = Substitute.For<IDocumentTitleQueries>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ARefusedText_AsksNeitherForTheSpaceNorForATitle()
    {
        var result = await Service().SearchAsync(_spaceId, new SearchQueryDto(" "), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe(ValidationError.Code);
        await _spaceAccess.DidNotReceive().FindAsync(Arg.Any<UserId>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await ShouldHaveReadNoTitleAsync();
    }

    [Fact]
    public async Task AnAnonymousCaller_IsRefused_AndNoTitleIsRead()
    {
        var result = await Service(StubCurrentUser.Anonymous)
            .SearchAsync(_spaceId, new SearchQueryDto("foret"), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await ShouldHaveReadNoTitleAsync();
    }

    [Fact]
    public async Task ASpaceTheCallerHasNoAccessTo_IsNotFound_AndNoTitleIsRead()
    {
        var result = await Service().SearchAsync(_spaceId, new SearchQueryDto("foret"), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
        await ShouldHaveReadNoTitleAsync();
    }

    [Fact]
    public async Task ACallerWhoIsNotTheGameMaster_IsAnsweredAsIfTheSpaceWereNotThere_AndNoTitleIsRead()
    {
        _spaceAccess.FindAsync(_callerId, _spaceId, Arg.Any<CancellationToken>())
            .Returns(new SpaceGrant((SpaceRole)42));

        var result = await Service().SearchAsync(_spaceId, new SearchQueryDto("foret"), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
        await ShouldHaveReadNoTitleAsync();
    }

    [Fact]
    public async Task TheGameMaster_ReadsTheFirstTwentyMatchesOfTheSpace_ForTheTextWithoutItsEdges()
    {
        var matches = new TitleMatches([new TitleMatch(Guid.CreateVersion7(), "Forêt", DateTimeOffset.UnixEpoch)], 23);
        GrantOwnership();
        _titles.FindAsync(_spaceId, "foret", 20, Arg.Any<CancellationToken>()).Returns(matches);

        var result = await Service().SearchAsync(_spaceId, new SearchQueryDto("  foret "), TestToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(matches);
    }

    [Fact]
    public async Task ATextOfWhichNothingIsLeft_IsRefusedOnItsField_WithoutBeingRepeated()
    {
        GrantOwnership();
        _titles.FindAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns((TitleMatches?)null);

        var result = await Service().SearchAsync(_spaceId, new SearchQueryDto("\u00A8"), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe(ValidationError.Code);
        var (field, messages) = result.Error.Details.ShouldNotBeNull().ShouldHaveSingleItem();
        field.ShouldBe("text");
        messages.ShouldHaveSingleItem().ShouldNotContain("\u00A8");
    }

    private void GrantOwnership() =>
        _spaceAccess.FindAsync(_callerId, _spaceId, Arg.Any<CancellationToken>())
            .Returns(new SpaceGrant(SpaceRole.Owner));

    private SearchService Service(StubCurrentUser? currentUser = null) =>
        new(_spaceAccess, _titles, new SearchInputPolicy(), currentUser ?? StubCurrentUser.WithId(_callerId));

    private async Task ShouldHaveReadNoTitleAsync() =>
        await _titles.DidNotReceive()
            .FindAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
}
