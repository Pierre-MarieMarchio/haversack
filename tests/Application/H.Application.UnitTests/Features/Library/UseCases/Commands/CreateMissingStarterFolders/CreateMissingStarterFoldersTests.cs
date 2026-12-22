using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Library.UseCases.Commands.CreateMissingStarterFolders;
using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Haversack.Application.UnitTests.TestDoubles;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.UseCases.Commands.CreateMissingStarterFolders;

public sealed class CreateMissingStarterFoldersTests
{
    private const int _pageSize = CreateMissingStarterFoldersCommandHandler.SpacesPerPage;

    private readonly ISpaceDirectory _spaces = Substitute.For<ISpaceDirectory>();
    private readonly IFolderQueries _folders = Substitute.For<IFolderQueries>();
    private readonly IStarterFolderService _starterFolders = Substitute.For<IStarterFolderService>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MoreSpacesThanOnePage_AreReadFromWhereThePageEnded_UntilAShortOne()
    {
        Guid[] first = [.. Enumerable.Range(0, _pageSize).Select(_ => Guid.CreateVersion7())];
        Guid[] second = [Guid.CreateVersion7()];
        _spaces.ListIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(first);
        _spaces.ListIdsAsync(first[^1], _pageSize, Arg.Any<CancellationToken>()).Returns(second);
        _folders.FindSpacesWithoutUnsortedAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyList<Guid>>());

        var repaired = await RunAsync(new StubLeaderLease());

        repaired.ShouldBe(_pageSize + 1);
        await _starterFolders.Received(1).CreateForSpaceAsync(second[0], Arg.Any<CancellationToken>());
        await _spaces.Received(2).ListIdsAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ACancellationDuringASpace_EndsThePass_BeforeTheNextSpace()
    {
        Guid[] page = [Guid.CreateVersion7(), Guid.CreateVersion7()];
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(TestToken);
        _spaces.ListIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(page);
        _folders.FindSpacesWithoutUnsortedAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(page);
        _starterFolders.CreateForSpaceAsync(page[0], Arg.Any<CancellationToken>()).Returns(async _ =>
        {
            await stopping.CancelAsync();
            stopping.Token.ThrowIfCancellationRequested();
        });

        await Should.ThrowAsync<OperationCanceledException>(() => Handler(new StubLeaderLease())
            .Handle(new CreateMissingStarterFoldersCommand(), stopping.Token)
            .AsTask());

        await _starterFolders.DidNotReceive().CreateForSpaceAsync(page[1], Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ALeaseHeldElsewhere_LeavesEverySpaceToItsHolder()
    {
        var repaired = await RunAsync(StubLeaderLease.HeldElsewhere());

        repaired.ShouldBe(0);
        await _spaces.DidNotReceive().ListIdsAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    private async Task<int> RunAsync(StubLeaderLease lease)
    {
        var run = await Handler(lease).Handle(new CreateMissingStarterFoldersCommand(), TestToken);

        return run.Value;
    }

    private CreateMissingStarterFoldersCommandHandler Handler(StubLeaderLease lease) =>
        new(
            _spaces,
            _folders,
            new SameScope(_starterFolders),
            lease,
            new RecordingLogger<CreateMissingStarterFoldersCommandHandler>());

    private sealed class SameScope(IStarterFolderService starterFolders) : IIsolatedRegistrationRunner
    {
        public Task<TResult> RunAsync<TService, TResult>(
            int position,
            Func<TService, CancellationToken, Task<TResult>> work,
            CancellationToken cancellationToken = default)
            where TService : notnull =>
            work((TService)starterFolders, cancellationToken);
    }
}
