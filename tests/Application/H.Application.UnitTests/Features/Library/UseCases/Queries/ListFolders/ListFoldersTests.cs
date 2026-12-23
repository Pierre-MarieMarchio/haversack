using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.UseCases.Queries.ListFolders;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Queries.ListFolders;

public sealed class ListFoldersTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceAccess _spaceAccess = Substitute.For<ISpaceAccess>();
    private readonly IFolderQueries _queries = Substitute.For<IFolderQueries>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AMalformedQuery_NeverReachesTheHandler()
    {
        var malformed = ListFoldersQueryValidatorTests.AWellFormedQuery() with { SpaceId = Guid.Empty };

        var result = await UseCase().Handle(malformed, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var query = ListFoldersQueryValidatorTests.AWellFormedQuery();

        var result = await UseCase(StubCurrentUser.Anonymous).Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _spaceAccess.DidNotReceive().FindAsync(Arg.Any<UserId>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _queries.DidNotReceive().GetForSpaceAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TheOwnerOfTheSpace_ReadsItsFolders()
    {
        var query = ListFoldersQueryValidatorTests.AWellFormedQuery();
        var folders = SomeFolders();
        _spaceAccess.FindAsync(_callerId, query.SpaceId, Arg.Any<CancellationToken>()).Returns(new SpaceGrant(SpaceRole.Owner));
        _queries.GetForSpaceAsync(query.SpaceId, Arg.Any<CancellationToken>()).Returns(folders);

        var result = await UseCase().Handle(query, TestToken);

        result.Value.ShouldBe(folders);
    }

    [Fact]
    public async Task ASpaceTheCallerHasNoAccessTo_IsNotFound_ThoughTheReadWouldReturnFolders()
    {
        var query = ListFoldersQueryValidatorTests.AWellFormedQuery();
        _spaceAccess.FindAsync(_callerId, query.SpaceId, Arg.Any<CancellationToken>()).Returns((SpaceGrant?)null);
        _queries.GetForSpaceAsync(query.SpaceId, Arg.Any<CancellationToken>()).Returns(SomeFolders());

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
    }

    [Fact]
    public async Task ACallerWhoIsNotTheGameMaster_IsAnsweredAsIfTheSpaceWereNotThere()
    {
        var query = ListFoldersQueryValidatorTests.AWellFormedQuery();
        _spaceAccess.FindAsync(_callerId, query.SpaceId, Arg.Any<CancellationToken>())
            .Returns(new SpaceGrant((SpaceRole)42));
        _queries.GetForSpaceAsync(query.SpaceId, Arg.Any<CancellationToken>()).Returns(SomeFolders());

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
    }

    private static List<FolderDto> SomeFolders() => [new(Guid.CreateVersion7(), "Alpha", false, 0)];

    private ValidatedHandler<ListFoldersQuery, Result<IReadOnlyList<FolderDto>>> UseCase(
        StubCurrentUser? caller = null) =>
        new(
            new ListFoldersQueryHandler(_spaceAccess, _queries, caller ?? StubCurrentUser.WithId(_callerId)).Handle,
            new ListFoldersQueryValidator());
}
