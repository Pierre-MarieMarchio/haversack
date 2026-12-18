using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Files.Ports.StoredFileTagQueries;
using Haversack.Application.Features.Files.Services;
using Haversack.Application.Features.Files.UseCases.Commands.DeleteStoredFile;
using Haversack.Application.Features.Files.UseCases.Queries.GetUsedFileTags;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Files.Model.Entities;
using Haversack.Domain.Features.Files.Model.Events;
using Haversack.Domain.Features.Files.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Files.UseCases.Commands.DeleteStoredFile;

public sealed class DeleteStoredFileTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly IStoredFileRepository _repository = Substitute.For<IStoredFileRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IStoredFileTagQueries _tagQueries = Substitute.For<IStoredFileTagQueries>();
    private readonly RecordingCacheStore _cache = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AnAnonymousCaller_IsRefused()
    {
        var result = await UseCaseFor(StubCurrentUser.Anonymous)
            .Handle(new DeleteStoredFileCommand(Guid.CreateVersion7()), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task AnAnonymousCaller_DeletesNothing()
    {
        await UseCaseFor(StubCurrentUser.Anonymous)
            .Handle(new DeleteStoredFileCommand(Guid.CreateVersion7()), TestToken);

        _repository.DidNotReceive().Remove(Arg.Any<StoredFile>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TheCallersOwnFile_HasItsRowRemovedAndCommitted()
    {
        var storedFile = GivenTheCallerOwnsAFile();

        var result = await UseCase().Handle(new DeleteStoredFileCommand(storedFile.Id), TestToken);

        result.IsSuccess.ShouldBeTrue();
        _repository.Received(1).Remove(storedFile);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TheCallersOwnFile_AnnouncesItsDeletionForTheContentToBeReclaimed()
    {
        var storedFile = GivenTheCallerOwnsAFile();

        await UseCase().Handle(new DeleteStoredFileCommand(storedFile.Id), TestToken);

        var announcement = storedFile.DomainEvents.OfType<StoredFileDeletedDomainEvent>().ShouldHaveSingleItem();
        announcement.StoredFileId.ShouldBe(storedFile.Id);
        announcement.OwnerId.ShouldBe(_callerId);
        announcement.ObjectKey.ShouldBe(storedFile.ObjectKey);
        announcement.OccurredOn.ShouldBe(TheClock.DefaultInstant);
    }

    [Fact]
    public async Task TheAnnouncement_CarriesTheKeyRatherThanLeavingItToBeLookedUp()
    {
        var storedFile = GivenTheCallerOwnsAFile();

        await UseCase().Handle(new DeleteStoredFileCommand(storedFile.Id), TestToken);

        storedFile.DomainEvents
            .OfType<StoredFileDeletedDomainEvent>()
            .Single()
            .ObjectKey.Value.ShouldBe(storedFile.ObjectKey.Value);
    }

    [Fact]
    public async Task TheCallersOwnFile_TakesItsTagsOffTheOwnersUsedTags()
    {
        var storedFile = GivenTheCallerOwnsAFile();
        var usedTags = new GetUsedFileTagsQueryHandler(_tagQueries, _cache, StubCurrentUser.WithId(_callerId));

        _tagQueries.GetUsedTagsForOwnerAsync(_callerId, Arg.Any<CancellationToken>()).Returns(["invoice"]);
        await usedTags.Handle(new GetUsedFileTagsQuery(), TestToken);

        await UseCase().Handle(new DeleteStoredFileCommand(storedFile.Id), TestToken);
        _tagQueries.GetUsedTagsForOwnerAsync(_callerId, Arg.Any<CancellationToken>()).Returns([]);

        var afterwards = await usedTags.Handle(new GetUsedFileTagsQuery(), TestToken);

        afterwards.Value.ShouldBeEmpty(
            "the list was cached before the delete: it has to be read again, or it keeps offering a tag "
            + "that no file carries any more.");
    }

    [Fact]
    public async Task TheUsedTags_AreClearedOnlyOnceTheDeleteIsCommitted()
    {
        var storedFile = GivenTheCallerOwnsAFile();
        int? clearedBeforeTheCommit = null;

        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ => { clearedBeforeTheCommit = _cache.Removed.Count; return 1; });

        await UseCase().Handle(new DeleteStoredFileCommand(storedFile.Id), TestToken);

        clearedBeforeTheCommit.ShouldBe(
            0,
            "a read between the clearing and the commit would cache the tags of the file still there, for a "
            + "whole minute.");
        _cache.Removed.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task APendingFile_IsDeletableToo()
    {
        var storedFile = AStoredFile.PendingOwnedBy(_callerId);
        _repository.GetAsync(_callerId, storedFile.Id, Arg.Any<CancellationToken>()).Returns(storedFile);

        var result = await UseCase().Handle(new DeleteStoredFileCommand(storedFile.Id), TestToken);

        result.IsSuccess.ShouldBeTrue();
        _repository.Received(1).Remove(storedFile);
    }

    [Fact]
    public async Task AMissingFile_IsReportedAsNotFoundRatherThanThrown()
    {
        var missingId = Guid.CreateVersion7();
        _repository.GetAsync(_callerId, missingId, Arg.Any<CancellationToken>()).Returns((StoredFile?)null);

        var result = await UseCase().Handle(new DeleteStoredFileCommand(missingId), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task AnEmptyId_IsAValidationFailure()
    {
        var result = await UseCase().Handle(new DeleteStoredFileCommand(Guid.Empty), TestToken);

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    private StoredFile GivenTheCallerOwnsAFile()
    {
        var storedFile = AStoredFile.AvailableOwnedBy(_callerId);
        _repository.GetAsync(_callerId, storedFile.Id, Arg.Any<CancellationToken>()).Returns(storedFile);

        return storedFile;
    }

    private ValidatedHandler<DeleteStoredFileCommand, Result> UseCase() => UseCaseFor(StubCurrentUser.WithId(_callerId));

    private ValidatedHandler<DeleteStoredFileCommand, Result> UseCaseFor(ICurrentUser currentUser) => new(new DeleteStoredFileCommandHandler(new StoredFileService(_repository, currentUser, FilesSettings.Default().AsOptions()),
        _repository,
        _unitOfWork,
        _cache,
        TheClock.Start()).Handle, new DeleteStoredFileCommandValidator());
}
