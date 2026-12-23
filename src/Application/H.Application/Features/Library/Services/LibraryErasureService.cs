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
        int erased = await RemoveContentOfAsync(spaceIds, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return erased;
    }

    public Task PrepareAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default) =>
        RemoveContentOfAsync(spaceIds, cancellationToken);

    private async Task<int> RemoveContentOfAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken)
    {
        var removedDocuments = await documents.GetForSpacesAsync(spaceIds, cancellationToken);

        foreach (var document in removedDocuments)
        {
            documents.Remove(document);
        }

        var removedFolders = await folders.GetForSpacesAsync(spaceIds, cancellationToken);

        foreach (var folder in removedFolders)
        {
            folders.Remove(folder);
        }

        return removedDocuments.Count + removedFolders.Count;
    }
}
