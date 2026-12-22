using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Services;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Haversack.Application.UnitTests.Features.Library.Services;

public sealed class FolderErasureServiceTests
{
    private readonly IFolderRepository _repository = Substitute.For<IFolderRepository>();

    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private static CancellationToken TestToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task EveryFolderOfTheSpaces_IsRemovedCountedAndSaved()
    {
        Guid[] spaceIds = [Guid.CreateVersion7(), Guid.CreateVersion7()];
        Folder[] folders = [.. spaceIds.Select(spaceId => Folder.CreateInitial(spaceId, StarterFolder.OfASharedSpace[0]))];
        _repository.GetForSpacesAsync(spaceIds, TestToken).Returns(folders);

        var removed = await new FolderErasureService(_repository, _unitOfWork).EraseAsync(spaceIds, TestToken);

        removed.ShouldBe(2);
        _repository.Received(1).Remove(folders[0]);
        _repository.Received(1).Remove(folders[1]);
        await _unitOfWork.Received(1).SaveChangesAsync(TestToken);
    }

    [Fact]
    public async Task PreparingTheErasure_RemovesEveryFolder_AndLeavesTheSaveToTheCaller()
    {
        Guid[] spaceIds = [Guid.CreateVersion7()];
        var folder = Folder.CreateInitial(spaceIds[0], StarterFolder.OfASharedSpace[0]);
        _repository.GetForSpacesAsync(spaceIds, TestToken).Returns([folder]);

        await new FolderErasureService(_repository, _unitOfWork).PrepareAsync(spaceIds, TestToken);

        _repository.Received(1).Remove(folder);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
