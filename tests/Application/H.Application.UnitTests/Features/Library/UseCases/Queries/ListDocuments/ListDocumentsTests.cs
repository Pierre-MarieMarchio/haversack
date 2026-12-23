using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.UseCases.Queries.ListDocuments;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Queries.ListDocuments;

public sealed class ListDocumentsTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private static readonly PagedResult<DocumentSummaryDto> _page = PagedResult.Offset<DocumentSummaryDto>(
        [new DocumentSummaryDto(Guid.CreateVersion7(), "Alpha", DateTimeOffset.UnixEpoch, null)], 1, 20, 1);

    private readonly ISpaceAccess _spaceAccess = Substitute.For<ISpaceAccess>();
    private readonly IFolderQueries _folders = Substitute.For<IFolderQueries>();
    private readonly IDocumentQueries _documents = Substitute.For<IDocumentQueries>();

    public ListDocumentsTests()
    {
        _folders.ExistsAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(true);
        _documents.GetPageForFolderAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid>(),
                Arg.Any<FeaturePageRequest<DocumentFilter>>(),
                Arg.Any<CancellationToken>())
            .Returns(_page);
    }

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AMalformedQuery_NeverReachesTheHandler()
    {
        var malformed = ListDocumentsQueryValidatorTests.AWellFormedQuery() with { FolderId = Guid.Empty };

        var result = await UseCase().Handle(malformed, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var query = ListDocumentsQueryValidatorTests.AWellFormedQuery();

        var result = await UseCase(StubCurrentUser.Anonymous).Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _spaceAccess.DidNotReceive().FindAsync(Arg.Any<UserId>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await ShouldHaveReadNothingAsync();
    }

    [Fact]
    public async Task TheOwnerOfTheSpace_ReadsThePageOfItsFolder()
    {
        var query = ListDocumentsQueryValidatorTests.AWellFormedQuery();
        GrantOwnership(query.SpaceId);

        var result = await UseCase().Handle(query, TestToken);

        result.Value.ShouldBe(_page);
        await _documents.Received(1).GetPageForFolderAsync(
            query.SpaceId, query.FolderId, Arg.Any<FeaturePageRequest<DocumentFilter>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ASpaceTheCallerHasNoAccessTo_IsNotFound_AndNothingIsRead()
    {
        var query = ListDocumentsQueryValidatorTests.AWellFormedQuery();
        _spaceAccess.FindAsync(_callerId, query.SpaceId, Arg.Any<CancellationToken>()).Returns((SpaceGrant?)null);

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
        await ShouldHaveReadNothingAsync();
    }

    [Fact]
    public async Task ACallerWhoIsNotTheGameMaster_IsAnsweredAsIfTheSpaceWereNotThere_AndNothingIsRead()
    {
        var query = ListDocumentsQueryValidatorTests.AWellFormedQuery();
        _spaceAccess.FindAsync(_callerId, query.SpaceId, Arg.Any<CancellationToken>())
            .Returns(new SpaceGrant((SpaceRole)42));

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
        await ShouldHaveReadNothingAsync();
    }

    [Fact]
    public async Task AFolderTheSpaceDoesNotHold_IsNotFound_AndNoPageIsRead()
    {
        var query = ListDocumentsQueryValidatorTests.AWellFormedQuery();
        GrantOwnership(query.SpaceId);
        _folders.ExistsAsync(query.SpaceId, query.FolderId, Arg.Any<CancellationToken>()).Returns(false);

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("folder.notFound");
        await ShouldHaveReadNoPageAsync();
    }

    [Fact]
    public async Task ASortOutsideThePolicy_IsRefused_AndNoPageIsRead()
    {
        var query = ListDocumentsQueryValidatorTests.AWellFormedQuery() with { Sort = "title" };
        GrantOwnership(query.SpaceId);

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("sort.invalid");
        await ShouldHaveReadNoPageAsync();
    }

    private void GrantOwnership(Guid spaceId) =>
        _spaceAccess.FindAsync(_callerId, spaceId, Arg.Any<CancellationToken>()).Returns(new SpaceGrant(SpaceRole.Owner));

    private async Task ShouldHaveReadNothingAsync()
    {
        await _folders.DidNotReceive().ExistsAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await ShouldHaveReadNoPageAsync();
    }

    private async Task ShouldHaveReadNoPageAsync() =>
        await _documents.DidNotReceive().GetPageForFolderAsync(
            Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<FeaturePageRequest<DocumentFilter>>(), Arg.Any<CancellationToken>());

    private ValidatedHandler<ListDocumentsQuery, Result<PagedResult<DocumentSummaryDto>>> UseCase(
        StubCurrentUser? caller = null) =>
        new(
            new ListDocumentsQueryHandler(_spaceAccess, _folders, _documents, caller ?? StubCurrentUser.WithId(_callerId)).Handle,
            new ListDocumentsQueryValidator());
}
