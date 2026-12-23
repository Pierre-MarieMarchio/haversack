using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Model.Errors;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Library.UseCases.Commands.CreateDocument;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Commands.CreateDocument;

public sealed class CreateDocumentTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly ISpaceAccess _spaceAccess = Substitute.For<ISpaceAccess>();
    private readonly IDocumentPlacementService _placement = Substitute.For<IDocumentPlacementService>();
    private readonly IDocumentRepository _repository = Substitute.For<IDocumentRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AMalformedCommand_NeverReachesTheHandler()
    {
        var malformed = CreateDocumentCommandValidatorTests.AWellFormedCommand() with { Title = " " };

        var result = await UseCase().Handle(malformed, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var command = CreateDocumentCommandValidatorTests.AWellFormedCommand();

        var result = await UseCase(StubCurrentUser.Anonymous).Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        await _spaceAccess.DidNotReceive().FindAsync(Arg.Any<UserId>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await NothingIsPlacedAsync();
        await NothingIsSavedAsync();
    }

    [Fact]
    public async Task TheOwnerOfTheSpace_GetsADocumentInTheFolderGivenToIt()
    {
        var command = CreateDocumentCommandValidatorTests.AWellFormedCommand() with { Title = "  Alpha  " };
        var folderId = FolderId.New();
        GrantOwnership(command.SpaceId);
        _placement.PlaceAsync(command.SpaceId, command.FolderId, Arg.Any<CancellationToken>()).Returns(folderId);

        var result = await UseCase().Handle(command, TestToken);

        result.Value.Value.Title.ShouldBe("Alpha");
        result.Value.Value.FolderId.ShouldBe(folderId.Value);
        _repository.Received(1).Add(Arg.Is<Document>(document =>
            document.SpaceId == command.SpaceId && document.Id.Value == result.Value.Value.Id));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AFolderThatCannotTakeTheDocument_IsAnsweredAsItIs_AndNothingIsSaved()
    {
        var command = CreateDocumentCommandValidatorTests.AWellFormedCommand() with { FolderId = Guid.CreateVersion7() };
        GrantOwnership(command.SpaceId);
        _placement.PlaceAsync(command.SpaceId, command.FolderId, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<FolderId>(FolderErrors.FolderNotFound(command.FolderId.Value)));

        var result = await UseCase().Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("folder.notFound");
        await NothingIsSavedAsync();
    }

    [Fact]
    public async Task ASpaceTheCallerHasNoAccessTo_IsNotFound_AndNothingIsSaved()
    {
        var command = CreateDocumentCommandValidatorTests.AWellFormedCommand();
        _spaceAccess.FindAsync(_callerId, command.SpaceId, Arg.Any<CancellationToken>()).Returns((SpaceGrant?)null);
        _placement.PlaceAsync(command.SpaceId, command.FolderId, Arg.Any<CancellationToken>()).Returns(FolderId.New());

        var result = await UseCase().Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
        await NothingIsPlacedAsync();
        await NothingIsSavedAsync();
    }

    [Fact]
    public async Task ACallerWhoIsNotTheGameMaster_IsAnsweredAsIfTheSpaceWereNotThere()
    {
        var command = CreateDocumentCommandValidatorTests.AWellFormedCommand();
        _spaceAccess.FindAsync(_callerId, command.SpaceId, Arg.Any<CancellationToken>())
            .Returns(new SpaceGrant((SpaceRole)42));
        _placement.PlaceAsync(command.SpaceId, command.FolderId, Arg.Any<CancellationToken>()).Returns(FolderId.New());

        var result = await UseCase().Handle(command, TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("space.notFound");
        await NothingIsPlacedAsync();
        await NothingIsSavedAsync();
    }

    private void GrantOwnership(Guid spaceId) =>
        _spaceAccess.FindAsync(_callerId, spaceId, Arg.Any<CancellationToken>()).Returns(new SpaceGrant(SpaceRole.Owner));

    private async Task NothingIsPlacedAsync() =>
        await _placement.DidNotReceive().PlaceAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>());

    private async Task NothingIsSavedAsync()
    {
        _repository.DidNotReceive().Add(Arg.Any<Document>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private ValidatedHandler<CreateDocumentCommand, Result<Versioned<DocumentDto>>> UseCase(
        StubCurrentUser? caller = null) =>
        new(
            new CreateDocumentCommandHandler(
                _spaceAccess,
                _placement,
                _repository,
                _unitOfWork,
                caller ?? StubCurrentUser.WithId(_callerId)).Handle,
            new CreateDocumentCommandValidator());
}
