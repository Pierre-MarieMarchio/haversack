using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Library.UseCases.Commands.EraseFoldersOfVanishedSpaces;
using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Haversack.Application.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Commands.EraseFoldersOfVanishedSpaces;

public sealed class EraseFoldersOfVanishedSpacesTests
{
    private const int _pageSize = EraseFoldersOfVanishedSpacesCommandHandler.SpacesPerPage;

    private readonly IFolderQueries _queries = Substitute.For<IFolderQueries>();
    private readonly ISpaceDirectory _spaces = Substitute.For<ISpaceDirectory>();
    private readonly ILibraryErasureService _erasure = Substitute.For<ILibraryErasureService>();
    private readonly RecordingLogger<EraseFoldersOfVanishedSpacesCommandHandler> _logger = new();
    private int _isolatedRuns;

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MoreSpacesThanOnePage_AreReadPageByPage_AndErasedOneSpaceAtATime_EachInItsOwnScope()
    {
        Guid[] first = [.. Enumerable.Range(0, _pageSize).Select(_ => Guid.CreateVersion7())];
        Guid[] second = [Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(first);
        _queries.ListSpaceIdsAsync(first[^1], _pageSize, Arg.Any<CancellationToken>()).Returns(second);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        var batches = new List<IReadOnlyList<Guid>>();
        _erasure.EraseAsync(Arg.Do<IReadOnlyList<Guid>>(batches.Add), Arg.Any<CancellationToken>()).Returns(5);

        var erased = await RunAsync(new StubLeaderLease());

        erased.ShouldBe((_pageSize + 1) * 5);
        batches.ShouldAllBe(batch => batch.Count == 1);
        batches.SelectMany(batch => batch).ShouldBe([.. first, .. second]);
        _isolatedRuns.ShouldBe(_pageSize + 1);
        await _queries.Received(2).ListSpaceIdsAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ASpaceThatFails_IsLoggedByItsId_AndTheNextOnesAreStillErased()
    {
        Guid[] page = [Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(page);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        _erasure.EraseAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromException<int>(new InvalidOperationException("refused")),
            _ => Task.FromResult(5),
            _ => Task.FromResult(5));

        var erased = await RunAsync(new StubLeaderLease());

        erased.ShouldBe(10);
        var entry = _logger.Entries.ShouldHaveSingleItem();
        entry.Level.ShouldBe(LogLevel.Error);
        entry.Message.ShouldContain(page[0].ToString());
    }

    [Fact]
    public async Task ACancellationDuringASpace_EndsThePass_BeforeTheNextSpace()
    {
        Guid[] page = [Guid.CreateVersion7(), Guid.CreateVersion7()];
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(TestToken);
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(page);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        var batches = new List<IReadOnlyList<Guid>>();
        _erasure.EraseAsync(Arg.Do<IReadOnlyList<Guid>>(batches.Add), Arg.Any<CancellationToken>()).Returns<int>(_ =>
        {
            stopping.Cancel();
            stopping.Token.ThrowIfCancellationRequested();

            return 0;
        });

        await Should.ThrowAsync<OperationCanceledException>(() => Handler(new StubLeaderLease())
            .Handle(new EraseFoldersOfVanishedSpacesCommand(), stopping.Token)
            .AsTask());

        batches.ShouldHaveSingleItem().ShouldBe([page[0]]);
    }

    [Fact]
    public async Task ASpaceThatStillExists_IsLeftAlone()
    {
        Guid[] page = [Guid.CreateVersion7(), Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(page);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([page[0]]);
        var batches = new List<IReadOnlyList<Guid>>();
        _erasure.EraseAsync(Arg.Do<IReadOnlyList<Guid>>(batches.Add), Arg.Any<CancellationToken>()).Returns(5);

        await RunAsync(new StubLeaderLease());

        batches.ShouldHaveSingleItem().ShouldBe([page[1]]);
    }

    [Fact]
    public async Task ALeaseHeldElsewhere_LeavesEveryFolderToItsHolder()
    {
        var erased = await RunAsync(StubLeaderLease.HeldElsewhere());

        erased.ShouldBe(0);
        await _queries.DidNotReceive().ListSpaceIdsAsync(
            Arg.Any<Guid?>(),
            Arg.Any<int>(),
            Arg.Any<CancellationToken>());
    }

    private async Task<int> RunAsync(StubLeaderLease lease)
    {
        var run = await Handler(lease).Handle(new EraseFoldersOfVanishedSpacesCommand(), TestToken);

        return run.Value;
    }

    private EraseFoldersOfVanishedSpacesCommandHandler Handler(StubLeaderLease lease) =>
        new(
            _queries,
            _spaces,
            new CountingScopes(this),
            lease,
            _logger);

    private sealed class CountingScopes(EraseFoldersOfVanishedSpacesTests test) : IIsolatedRegistrationRunner
    {
        public Task<TResult> RunAsync<TService, TResult>(
            int position,
            Func<TService, CancellationToken, Task<TResult>> work,
            CancellationToken cancellationToken = default)
            where TService : notnull
        {
            test._isolatedRuns++;

            return work((TService)test._erasure, cancellationToken);
        }
    }
}
