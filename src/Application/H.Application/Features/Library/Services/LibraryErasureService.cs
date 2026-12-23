using Haversack.Application.Core.Common.Ports;
using Haversack.Domain.Features.Library.Repositories;

namespace Haversack.Application.Features.Library.Services;

internal sealed class LibraryErasureService(
    IFolderRepository folders,
    IDocumentRepository documents,
    IUnitOfWork unitOfWork)
    : ILibraryErasureService, ISpaceContentErasure
{
    public async Task<int> EraseAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default)
    {
        int erasedFolders = await RemoveContentOfAsync(spaceIds, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return erasedFolders;
    }

    public Task PrepareAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default) =>
        RemoveContentOfAsync(spaceIds, cancellationToken);

    private async Task<int> RemoveContentOfAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken)
    {
        foreach (var document in await documents.GetForSpacesAsync(spaceIds, cancellationToken))
        {
            documents.Remove(document);
        }

        var removed = await folders.GetForSpacesAsync(spaceIds, cancellationToken);

        foreach (var folder in removed)
        {
            folders.Remove(folder);
        }

        // Folders only: the pass that reports this number is named for them.
        return removed.Count;
    }
}
