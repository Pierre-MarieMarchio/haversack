using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Library.UseCases.Commands.EraseFoldersOfVanishedSpaces;
using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Haversack.Application.UnitTests.TestDoubles;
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
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MoreSpacesThanOnePage_AreErasedAndSavedPageByPage_UntilAShortOne()
    {
        Guid[] first = [.. Enumerable.Range(0, _pageSize).Select(_ => Guid.CreateVersion7())];
        Guid[] second = [Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(first);
        _queries.ListSpaceIdsAsync(first[^1], _pageSize, Arg.Any<CancellationToken>()).Returns(second);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns([]);
        _erasure.PrepareAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyList<Guid>>().Count);

        var erased = await RunAsync(new StubLeaderLease());

        erased.ShouldBe(_pageSize + 1);
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _queries.Received(2).ListSpaceIdsAsync(Arg.Any<Guid?>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task APageWhoseSpacesAllExist_IsNeitherLoadedNorSaved()
    {
        Guid[] page = [Guid.CreateVersion7()];
        _queries.ListSpaceIdsAsync(null, _pageSize, Arg.Any<CancellationToken>()).Returns(page);
        _spaces.FindExistingAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>()).Returns(page);

        await RunAsync(new StubLeaderLease());

        await _erasure.DidNotReceive().PrepareAsync(
            Arg.Any<IReadOnlyList<Guid>>(),
            Arg.Any<CancellationToken>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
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
        var handler = new EraseFoldersOfVanishedSpacesCommandHandler(
            _queries,
            _spaces,
            _erasure,
            _unitOfWork,
            lease);

        var run = await handler.Handle(new EraseFoldersOfVanishedSpacesCommand(), TestToken);

        return run.Value;
    }
}
