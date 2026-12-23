using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Services;

public sealed class StarterFolderServiceTests
{
    private static readonly Guid _spaceId = Guid.CreateVersion7();

    private readonly IFolderQueries _queries = Substitute.For<IFolderQueries>();
    private readonly IFolderRepository _repository = Substitute.For<IFolderRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ASpaceWithoutAnUnsortedFolder_IsGivenTheStarterFolders_AndTheyAreSaved()
    {
        var added = new List<Folder>();
        _queries.GetForSpaceAsync(_spaceId, Arg.Any<CancellationToken>()).Returns([]);
        _repository.Add(Arg.Do<Folder>(added.Add));

        await Service().CreateForSpaceAsync(_spaceId, TestToken);

        added.Select(folder => folder.Name).ShouldBe(["Personnages", "Joueurs", "Scénarios", "Notes", "Non classés"]);
        added.ShouldAllBe(folder => folder.SpaceId == _spaceId);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ASpaceThatHasAFolderButNotTheUnsortedOne_IsGivenTheStarterFolders()
    {
        var added = new List<Folder>();
        _queries.GetForSpaceAsync(_spaceId, Arg.Any<CancellationToken>())
            .Returns([new FolderDto(Guid.CreateVersion7(), "Lieux", false, 0)]);
        _repository.Add(Arg.Do<Folder>(added.Add));

        await Service().CreateForSpaceAsync(_spaceId, TestToken);

        added.Select(folder => folder.Name).ShouldBe(["Personnages", "Joueurs", "Scénarios", "Notes", "Non classés"]);
    }

    [Fact]
    public async Task ASpaceThatHasItsUnsortedFolderButNoLongerNotes_IsGivenNothing()
    {
        _queries.GetForSpaceAsync(_spaceId, Arg.Any<CancellationToken>()).Returns(
        [
            new FolderDto(Guid.CreateVersion7(), "Personnages", false, 0),
            new FolderDto(Guid.CreateVersion7(), "Non classés", true, 0),
        ]);

        await Service().CreateForSpaceAsync(_spaceId, TestToken);

        _repository.DidNotReceive().Add(Arg.Any<Folder>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private StarterFolderService Service() => new(_queries, _repository, _unitOfWork);
}
