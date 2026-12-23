using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Services;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Services;

public sealed class LibraryErasureServiceTests
{
    private readonly IFolderRepository _folders = Substitute.For<IFolderRepository>();

    private readonly IDocumentRepository _documents = Substitute.For<IDocumentRepository>();

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TheDocumentsAndFoldersOfTheSpaces_AreRemovedInOneSave_AndTheFoldersCounted()
    {
        Guid[] spaceIds = [Guid.CreateVersion7(), Guid.CreateVersion7()];
        Folder[] folders = [.. spaceIds.Select(FolderOf)];
        Document[] documents = [DocumentIn(folders[0]), DocumentIn(folders[0]), DocumentIn(folders[1])];
        _folders.GetForSpacesAsync(spaceIds, TestToken).Returns(folders);
        _documents.GetForSpacesAsync(spaceIds, TestToken).Returns(documents);

        var removed = await Service().EraseAsync(spaceIds, TestToken);

        removed.ShouldBe(2);
        _documents.Received(1).Remove(documents[0]);
        _documents.Received(1).Remove(documents[1]);
        _documents.Received(1).Remove(documents[2]);
        _folders.Received(1).Remove(folders[0]);
        _folders.Received(1).Remove(folders[1]);
        await _unitOfWork.Received(1).SaveChangesAsync(TestToken);
    }

    [Fact]
    public async Task PreparingTheErasure_RemovesDocumentsAndFolders_AndLeavesTheSaveToTheCaller()
    {
        Guid[] spaceIds = [Guid.CreateVersion7()];
        var folder = FolderOf(spaceIds[0]);
        var document = DocumentIn(folder);
        _folders.GetForSpacesAsync(spaceIds, TestToken).Returns([folder]);
        _documents.GetForSpacesAsync(spaceIds, TestToken).Returns([document]);

        await Service().PrepareAsync(spaceIds, TestToken);

        _documents.Received(1).Remove(document);
        _folders.Received(1).Remove(folder);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static Folder FolderOf(Guid spaceId) => Folder.CreateInitial(spaceId, StarterFolder.OfASharedSpace[0]);

    private static Document DocumentIn(Folder folder) => Document.Create(folder.SpaceId, folder.Id, "Alpha");

    private LibraryErasureService Service() => new(_folders, _documents, _unitOfWork);
}
