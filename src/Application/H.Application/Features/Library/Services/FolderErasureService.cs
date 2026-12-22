using Haversack.Application.Core.Common.Ports;
using Haversack.Domain.Features.Library.Repositories;

namespace Haversack.Application.Features.Library.Services;

internal sealed class FolderErasureService(IFolderRepository repository)
    : IFolderErasureService, ISpaceContentErasure
{
    public async Task<int> PrepareAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default)
    {
        var folders = await repository.GetForSpacesAsync(spaceIds, cancellationToken);

        foreach (var folder in folders)
        {
            repository.Remove(folder);
        }

        return folders.Count;
    }

    Task ISpaceContentErasure.PrepareAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken) =>
        PrepareAsync(spaceIds, cancellationToken);
}
