using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Files.Model.Dtos;
using Haversack.Application.Features.Files.Ports.StoredFileTagQueries;
using Haversack.Application.Features.Files.Services;
using Haversack.Application.Features.Files.UseCases.Commands.ReplaceStoredFileTags;
using Haversack.Application.Features.Files.UseCases.Queries.GetUsedFileTags;
using Haversack.Application.UnitTests.TestDoubles;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Files.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Files.UseCases.Commands.ReplaceStoredFileTags;

public sealed class ReplaceStoredFileTagsTests
{
    private static readonly UserId _callerId = UserId.Create(Guid.CreateVersion7());

    private readonly IStoredFileRepository _repository = Substitute.For<IStoredFileRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IStoredFileTagQueries _tagQueries = Substitute.For<IStoredFileTagQueries>();
    private readonly RecordingCacheStore _cache = new();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReplacingTheTags_ClearsTheEntryTheUsedTagsAreReadFrom()
    {
        var storedFile = AStoredFile.AvailableOwnedBy(_callerId);
        _repository.GetAsync(_callerId, storedFile.Id, Arg.Any<CancellationToken>()).Returns(storedFile);

        var usedTags = new GetUsedFileTagsQueryHandler(_tagQueries, _cache, StubCurrentUser.WithId(_callerId));

        _tagQueries.GetUsedTagsForOwnerAsync(_callerId, Arg.Any<CancellationToken>()).Returns(["invoice"]);
        await usedTags.Handle(new GetUsedFileTagsQuery(), TestToken);

        var replaced = await UseCase().Handle(new ReplaceStoredFileTagsCommand(storedFile.Id, ["receipt"]), TestToken);
        _tagQueries.GetUsedTagsForOwnerAsync(_callerId, Arg.Any<CancellationToken>()).Returns(["receipt"]);

        var afterwards = await usedTags.Handle(new GetUsedFileTagsQuery(), TestToken);

        replaced.IsSuccess.ShouldBeTrue();
        afterwards.Value.ShouldBe(
            ["receipt"],
            "the replacement has to clear the very entry the list is cached under: clearing any other "
            + "leaves the old tags on offer until the entry expires.");
    }

    [Fact]
    public async Task TheUsedTags_AreClearedOnlyOnceTheReplacementIsCommitted()
    {
        var storedFile = AStoredFile.AvailableOwnedBy(_callerId);
        _repository.GetAsync(_callerId, storedFile.Id, Arg.Any<CancellationToken>()).Returns(storedFile);
        int? clearedBeforeTheCommit = null;

        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ => { clearedBeforeTheCommit = _cache.Removed.Count; return 1; });

        await UseCase().Handle(new ReplaceStoredFileTagsCommand(storedFile.Id, ["receipt"]), TestToken);

        clearedBeforeTheCommit.ShouldBe(
            0,
            "a read between the clearing and the commit would cache the tags from before the replacement, for "
            + "a whole minute.");
        _cache.Removed.ShouldNotBeEmpty();
    }

    private ValidatedHandler<ReplaceStoredFileTagsCommand, Result<Versioned<StoredFileDto>>> UseCase() =>
        new(
            new ReplaceStoredFileTagsCommandHandler(
                new StoredFileService(_repository, StubCurrentUser.WithId(_callerId), FilesSettings.Default().AsOptions()),
                _unitOfWork,
                _cache).Handle,
            new ReplaceStoredFileTagsCommandValidator());
}
