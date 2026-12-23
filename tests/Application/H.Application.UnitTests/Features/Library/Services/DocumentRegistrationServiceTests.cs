using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Services;

public sealed class DocumentRegistrationServiceTests
{
    private static readonly Guid _spaceId = Guid.CreateVersion7();
    private static readonly FolderId _folderId = FolderId.New();

    private readonly IDocumentQueries _documents = Substitute.For<IDocumentQueries>();
    private readonly IDocumentRepository _repository = Substitute.For<IDocumentRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ASpaceWithRoom_GetsTheDocument_InTheFolderGivenToIt()
    {
        var registered = await RegisterAsync(new RecordingSpaceDocumentLock());

        registered.Value.SpaceId.ShouldBe(_spaceId);
        registered.Value.FolderId.ShouldBe(_folderId);
        registered.Value.Title.ShouldBe("Alpha");
        _repository.Received(1).Add(registered.Value);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AFullSpace_IsRefused_AndNothingIsAddedOrSaved()
    {
        _documents.CountForSpaceAsync(_spaceId, Arg.Any<CancellationToken>()).Returns(2000);

        var registered = await RegisterAsync(new RecordingSpaceDocumentLock());

        registered.IsFailure.ShouldBeTrue();
        registered.Error!.Code.ShouldBe("document.limitReached");
        await NothingIsAddedOrSavedAsync();
    }

    [Fact]
    public async Task AWaitForTheLockPastItsLimit_IsAnsweredBusy_AndNothingIsAddedOrSaved()
    {
        var registered = await RegisterAsync(new RecordingSpaceDocumentLock { TimesOut = true });

        registered.IsFailure.ShouldBeTrue();
        registered.Error!.Code.ShouldBe("document.limitBusy");
        registered.Error.Type.ShouldBe(ErrorType.Conflict);
        await NothingIsAddedOrSavedAsync();
    }

    [Fact]
    public async Task TheCountAndTheWrite_HappenWhileTheLockIsHeldForThisSpace()
    {
        var documentLock = new RecordingSpaceDocumentLock();
        Guid? heldAtTheCount = null;
        Guid? heldAtTheAdd = null;
        Guid? heldAtTheSave = null;
        _documents.CountForSpaceAsync(_spaceId, Arg.Any<CancellationToken>()).Returns(_ =>
        {
            heldAtTheCount = documentLock.HeldFor;

            return 1999;
        });
        _repository.When(repository => repository.Add(Arg.Any<Document>()))
            .Do(_ => heldAtTheAdd = documentLock.HeldFor);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
        {
            heldAtTheSave = documentLock.HeldFor;

            return 1;
        });

        var registered = await RegisterAsync(documentLock);

        registered.IsSuccess.ShouldBeTrue();
        heldAtTheCount.ShouldBe(_spaceId);
        heldAtTheAdd.ShouldBe(_spaceId);
        heldAtTheSave.ShouldBe(_spaceId);
    }

    [Fact]
    public async Task AReplayedAttempt_AddsADocumentOfItsOwn()
    {
        var added = new List<Document>();
        _repository.When(repository => repository.Add(Arg.Any<Document>()))
            .Do(call => added.Add(call.Arg<Document>()));

        var registered = await RegisterAsync(new RecordingSpaceDocumentLock { ReplaysTheWork = true });

        added.Count.ShouldBe(2);
        added[1].ShouldNotBeSameAs(added[0]);
        registered.Value.ShouldBeSameAs(added[1]);
    }

    private Task<Result<Document>> RegisterAsync(RecordingSpaceDocumentLock documentLock) =>
        new DocumentRegistrationService(_documents, documentLock, _repository, _unitOfWork)
            .RegisterAsync(_spaceId, _folderId, "Alpha", TestToken);

    private async Task NothingIsAddedOrSavedAsync()
    {
        _repository.DidNotReceive().Add(Arg.Any<Document>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
