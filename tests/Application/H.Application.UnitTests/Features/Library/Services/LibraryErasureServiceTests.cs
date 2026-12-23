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
    public async Task TheDocumentsAndFoldersOfTheSpaces_AreRemovedInOneSave_AndAllCounted()
    {
        Guid[] spaceIds = [Guid.CreateVersion7(), Guid.CreateVersion7()];
        Folder[] folders = [.. spaceIds.Select(FolderOf)];
        _folders.GetForSpacesAsync(spaceIds, TestToken).Returns(folders);
        _documents.RemoveForSpacesAsync(spaceIds, TestToken).Returns(3);

        var removed = await Service().EraseAsync(spaceIds, TestToken);

        removed.ShouldBe(5);
        await _documents.Received(1).RemoveForSpacesAsync(spaceIds, TestToken);
        _folders.Received(1).Remove(folders[0]);
        _folders.Received(1).Remove(folders[1]);
        await _unitOfWork.Received(1).SaveChangesAsync(TestToken);
    }

    [Fact]
    public async Task PreparingTheErasure_RemovesDocumentsAndFolders_AndLeavesTheSaveToTheCaller()
    {
        Guid[] spaceIds = [Guid.CreateVersion7()];
        var folder = FolderOf(spaceIds[0]);
        _folders.GetForSpacesAsync(spaceIds, TestToken).Returns([folder]);

        await Service().PrepareAsync(spaceIds, TestToken);

        await _documents.Received(1).RemoveForSpacesAsync(spaceIds, TestToken);
        _folders.Received(1).Remove(folder);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static Folder FolderOf(Guid spaceId) => Folder.CreateInitial(spaceId, StarterFolder.OfASharedSpace[0]);

    private LibraryErasureService Service() => new(_folders, _documents, _unitOfWork);
}
