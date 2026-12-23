using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Errors;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Application.Features.Library.Services;

internal sealed class DocumentPlacementService(
    IFolderQueries folders,
    IIsolatedRegistrationRunner isolation) : IDocumentPlacementService
{
    public async Task<Result<FolderId>> PlaceAsync(
        Guid spaceId,
        Guid? requestedFolderId,
        CancellationToken cancellationToken = default)
    {
        if (requestedFolderId is { } requested)
        {
            return await folders.ExistsAsync(spaceId, requested, cancellationToken)
                ? FolderId.Create(requested)
                : Result.Failure<FolderId>(FolderErrors.FolderNotFound(requested));
        }

        var unsorted = await folders.FindUnsortedAsync(spaceId, cancellationToken)
            ?? await CreateStarterFoldersAsync(spaceId, cancellationToken);

        return FolderId.Create(unsorted);
    }

    private async Task<Guid> CreateStarterFoldersAsync(Guid spaceId, CancellationToken cancellationToken)
    {
        // In a context of its own: the conflict that service swallows leaves its folders pending in the context that
        // saved them, and the next save there, the document's, would fail.
        await isolation.RunAsync<IStarterFolderService, bool>(
            position: 0,
            async (starterFolders, token) =>
            {
                await starterFolders.CreateForSpaceAsync(spaceId, token);

                return true;
            },
            cancellationToken);

        return await folders.FindUnsortedAsync(spaceId, cancellationToken)
            ?? throw new InvalidOperationException($"Space '{spaceId}' has no unsorted folder once its starter folders are made.");
    }
}
