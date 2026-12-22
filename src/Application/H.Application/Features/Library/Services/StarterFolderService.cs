using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Domain.Features.Library.Repositories;

namespace Haversack.Application.Features.Library.Services;

internal sealed class StarterFolderService(
    IFolderQueries queries,
    IFolderRepository repository,
    IUnitOfWork unitOfWork) : IStarterFolderService
{
    public async Task CreateForSpaceAsync(Guid spaceId, CancellationToken cancellationToken = default)
    {
        var folders = await queries.GetForSpaceAsync(spaceId, cancellationToken);

        if (folders.Any(folder => folder.IsUnsorted))
        {
            return;
        }

        foreach (var starter in StarterFolder.OfASharedSpace)
        {
            repository.Add(Folder.CreateInitial(spaceId, starter));
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (UniquenessConflictException)
        {
            // Another run saved them between the read above and this save: the space has its folders.
        }
    }
}
