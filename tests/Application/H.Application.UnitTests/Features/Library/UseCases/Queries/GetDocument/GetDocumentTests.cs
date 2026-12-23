using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Application.Features.Library.UseCases.Queries.GetDocument;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Queries.GetDocument;

public sealed class GetDocumentTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceAccess _spaceAccess = Substitute.For<ISpaceAccess>();
    private readonly IDocumentQueries _queries = Substitute.For<IDocumentQueries>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AMalformedQuery_NeverReachesTheHandler()
    {
        var malformed = GetDocumentQueryValidatorTests.AWellFormedQuery() with { DocumentId = Guid.Empty };

        var result = await UseCase().Handle(malformed, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var query = GetDocumentQueryValidatorTests.AWellFormedQuery();

        var result = await UseCase(StubCurrentUser.Anonymous).Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _spaceAccess.DidNotReceive().FindAsync(Arg.Any<UserId>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await _queries.DidNotReceive().GetAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TheOwnerOfTheSpace_ReadsItsDocument()
    {
        var query = GetDocumentQueryValidatorTests.AWellFormedQuery();
        var document = ADocument(query.DocumentId);
        GrantOwnership(query.SpaceId);
        _queries.GetAsync(query.SpaceId, query.DocumentId, Arg.Any<CancellationToken>()).Returns(document);

        var result = await UseCase().Handle(query, TestToken);

        result.Value.ShouldBe(document);
    }

    [Fact]
    public async Task ADocumentTheSpaceDoesNotHold_IsNotFound()
    {
        var query = GetDocumentQueryValidatorTests.AWellFormedQuery();
        GrantOwnership(query.SpaceId);
        _queries.GetAsync(query.SpaceId, query.DocumentId, Arg.Any<CancellationToken>())
            .Returns((Versioned<DocumentDto>?)null);

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("document.notFound");
    }

    [Fact]
    public async Task ASpaceTheCallerHasNoAccessTo_IsNotFound_ThoughTheReadWouldReturnTheDocument()
    {
        var query = GetDocumentQueryValidatorTests.AWellFormedQuery();
        _spaceAccess.FindAsync(_callerId, query.SpaceId, Arg.Any<CancellationToken>()).Returns((SpaceGrant?)null);
        _queries.GetAsync(query.SpaceId, query.DocumentId, Arg.Any<CancellationToken>()).Returns(ADocument(query.DocumentId));

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
    }

    [Fact]
    public async Task ACallerWhoIsNotTheGameMaster_IsAnsweredAsIfTheSpaceWereNotThere()
    {
        var query = GetDocumentQueryValidatorTests.AWellFormedQuery();
        _spaceAccess.FindAsync(_callerId, query.SpaceId, Arg.Any<CancellationToken>())
            .Returns(new SpaceGrant((SpaceRole)42));
        _queries.GetAsync(query.SpaceId, query.DocumentId, Arg.Any<CancellationToken>()).Returns(ADocument(query.DocumentId));

        var result = await UseCase().Handle(query, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
    }

    private void GrantOwnership(Guid spaceId) =>
        _spaceAccess.FindAsync(_callerId, spaceId, Arg.Any<CancellationToken>()).Returns(new SpaceGrant(SpaceRole.Owner));

    private static Versioned<DocumentDto> ADocument(Guid documentId) => new(
        new DocumentDto(documentId, Guid.CreateVersion7(), "Alpha", DateTimeOffset.UnixEpoch, null, 1, []),
        1u);

    private ValidatedHandler<GetDocumentQuery, Result<Versioned<DocumentDto>>> UseCase(
        StubCurrentUser? caller = null) =>
        new(
            new GetDocumentQueryHandler(_spaceAccess, _queries, caller ?? StubCurrentUser.WithId(_callerId)).Handle,
            new GetDocumentQueryValidator());
}
