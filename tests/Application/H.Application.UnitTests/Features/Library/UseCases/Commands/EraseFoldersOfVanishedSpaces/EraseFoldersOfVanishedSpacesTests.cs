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
    private readonly IFolderErasureService _erasure = Substitute.For<IFolderErasureService>();
    private readonly RecordingLogger<EraseFoldersOfVanishedSpacesCommandHandler> _logger = new();
    private int _isolatedRuns;

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MoreSpacesThanOnePage_AreErasedPageByPage_EachInItsOwnScope_UntilAShortOne()
    {
        Guid[] first = [.. Enumerable.Range(0, _pageSize).Select(_ => Guid.CreateVersion7())];
        Guid[] second = [Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(first);
        _queries.ListSpaceIdsAsync(first[^1], _pageSize, Arg.Any<CancellationToken>()).Returns(second);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        _erasure.EraseAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyList<Guid>>().Count);

        var erased = await RunAsync(new StubLeaderLease());

        erased.ShouldBe(_pageSize + 1);
        _isolatedRuns.ShouldBe(2);
        await _queries.Received(2).ListSpaceIdsAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ABatchThatFails_IsLogged_AndOnlyTheNextOneIsCounted()
    {
        Guid[] first = [.. Enumerable.Range(0, _pageSize).Select(_ => Guid.CreateVersion7())];
        Guid[] second = [Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(first);
        _queries.ListSpaceIdsAsync(first[^1], _pageSize, Arg.Any<CancellationToken>()).Returns(second);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        _erasure.EraseAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(
            _ => Task.FromException<int>(new InvalidOperationException("refused")),
            call => Task.FromResult(call.Arg<IReadOnlyList<Guid>>().Count));

        var erased = await RunAsync(new StubLeaderLease());

        erased.ShouldBe(1);
        _logger.Entries.ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Error);
    }

    [Fact]
    public async Task ACancellationDuringABatch_EndsThePass_BeforeTheNextBatch()
    {
        Guid[] first = [.. Enumerable.Range(0, _pageSize).Select(_ => Guid.CreateVersion7())];
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(TestToken);
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(first);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        _erasure.EraseAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns<int>(_ =>
        {
            stopping.Cancel();
            stopping.Token.ThrowIfCancellationRequested();

            return 0;
        });

        await Should.ThrowAsync<OperationCanceledException>(() => Handler(new StubLeaderLease())
            .Handle(new EraseFoldersOfVanishedSpacesCommand(), stopping.Token)
            .AsTask());

        await _queries.Received(1).ListSpaceIdsAsync(
            Arg.Any<Guid?>(),
            Arg.Any<int>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task APageWhoseSpacesAllExist_IsNotErased()
    {
        Guid[] page = [Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(page);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(page);

        await RunAsync(new StubLeaderLease());

        _isolatedRuns.ShouldBe(0);
        await _erasure.DidNotReceive().EraseAsync(
            Arg.Any<IReadOnlyList<Guid>>(),
            Arg.Any<CancellationToken>());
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
