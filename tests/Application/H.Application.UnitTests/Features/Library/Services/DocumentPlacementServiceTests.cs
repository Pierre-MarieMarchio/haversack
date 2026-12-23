using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Services;

public sealed class DocumentPlacementServiceTests
{
    private static readonly Guid _spaceId = Guid.CreateVersion7();

    private readonly IFolderQueries _folders = Substitute.For<IFolderQueries>();
    private readonly IStarterFolderService _starterFolders = Substitute.For<IStarterFolderService>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AFolderOfTheSpace_TakesTheDocument()
    {
        var folderId = Guid.CreateVersion7();
        _folders.ExistsAsync(_spaceId, folderId, Arg.Any<CancellationToken>()).Returns(true);

        var placed = await PlaceAsync(folderId);

        placed.Value.Value.ShouldBe(folderId);
    }

    [Fact]
    public async Task AFolderTheSpaceDoesNotHold_IsNotFound_AndNoFolderTakesItsPlace()
    {
        var folderId = Guid.CreateVersion7();
        _folders.FindUnsortedAsync(_spaceId, Arg.Any<CancellationToken>()).Returns(Guid.CreateVersion7());

        var placed = await PlaceAsync(folderId);

        placed.IsFailure.ShouldBeTrue();
        placed.Error!.Code.ShouldBe("folder.notFound");
        await _starterFolders.DidNotReceive().CreateForSpaceAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WithoutAFolder_TheDocumentGoesToTheUnsortedOne()
    {
        var unsorted = Guid.CreateVersion7();
        _folders.FindUnsortedAsync(_spaceId, Arg.Any<CancellationToken>()).Returns(unsorted);

        var placed = await PlaceAsync(null);

        placed.Value.Value.ShouldBe(unsorted);
        await _starterFolders.DidNotReceive().CreateForSpaceAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ASpaceWithoutItsUnsortedFolder_GetsItsStarterFoldersApart_ThenTakesTheDocument()
    {
        var unsorted = Guid.CreateVersion7();
        _folders.FindUnsortedAsync(_spaceId, Arg.Any<CancellationToken>()).Returns((Guid?)null, unsorted);

        var placed = await PlaceAsync(null);

        placed.Value.Value.ShouldBe(unsorted);
        await _starterFolders.Received(1).CreateForSpaceAsync(_spaceId, Arg.Any<CancellationToken>());
    }

    private Task<Result<FolderId>> PlaceAsync(Guid? folderId) =>
        new DocumentPlacementService(_folders, new SameScope(_starterFolders)).PlaceAsync(_spaceId, folderId, TestToken);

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
