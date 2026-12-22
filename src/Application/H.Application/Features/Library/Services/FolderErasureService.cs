using Haversack.Application.Core.Common.Ports;
using Haversack.Domain.Features.Library.Repositories;

namespace Haversack.Application.Features.Library.Services;

internal sealed class FolderErasureService(IFolderRepository repository, IUnitOfWork unitOfWork)
    : IFolderErasureService, ISpaceContentErasure
{
    public async Task<int> EraseAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default)
    {
        int erased = await RemoveFoldersOfAsync(spaceIds, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return erased;
    }

    public Task PrepareAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default) =>
        RemoveFoldersOfAsync(spaceIds, cancellationToken);

    private async Task<int> RemoveFoldersOfAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken)
    {
        var folders = await repository.GetForSpacesAsync(spaceIds, cancellationToken);

        foreach (var folder in folders)
        {
            repository.Remove(folder);
        }

        return folders.Count;
    }
}
