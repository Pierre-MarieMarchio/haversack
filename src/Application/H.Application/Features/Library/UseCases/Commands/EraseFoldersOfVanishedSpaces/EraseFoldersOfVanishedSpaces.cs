using System.Runtime.CompilerServices;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Haversack.Application.Features.Library.UseCases.Commands.EraseFoldersOfVanishedSpaces;

public sealed record EraseFoldersOfVanishedSpacesCommand : ICommand<Result<int>>;

public sealed class EraseFoldersOfVanishedSpacesCommandHandler(
    IFolderQueries queries,
    ISpaceDirectory spaces,
    IIsolatedRegistrationRunner isolation,
    ILeaderLease lease,
    ILogger<EraseFoldersOfVanishedSpacesCommandHandler> logger)
    : ICommandHandler<EraseFoldersOfVanishedSpacesCommand, Result<int>>
{
    internal const int SpacesPerPage = 500;

    private const string _leaseName = "haversack.library.erase-folders-of-vanished-spaces";

    public async ValueTask<Result<int>> Handle(
        EraseFoldersOfVanishedSpacesCommand command,
        CancellationToken cancellationToken)
    {
        int erased = 0;

        await lease.TryRunExclusivelyAsync(
            _leaseName,
            async leaseToken => erased = await EraseAsync(leaseToken),
            cancellationToken);

        return erased;
    }

    private async Task<int> EraseAsync(CancellationToken cancellationToken)
    {
        int erased = 0;

        await foreach (var page in PagesOfSpacesNamedByFolders(cancellationToken))
        {
            var existing = await spaces.FindExistingAsync(page, cancellationToken);

            // One space at a time: an erasure loads every document it removes.
            foreach (var spaceId in page.Except(existing))
            {
                erased += await TryEraseAsync(spaceId, cancellationToken);
            }
        }

        return erased;
    }

    // Documents need no walk of their own: each one is in a folder of its space.
    private async IAsyncEnumerable<IReadOnlyList<Guid>> PagesOfSpacesNamedByFolders(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Guid? after = null;
        IReadOnlyList<Guid> page;

        do
        {
            page = await queries.ListSpaceIdsAsync(after, SpacesPerPage, cancellationToken);

            if (page.Count > 0)
            {
                yield return page;
                after = page[^1];
            }
        }
        while (page.Count == SpacesPerPage);
    }

    private async Task<int> TryEraseAsync(Guid spaceId, CancellationToken cancellationToken)
    {
        try
        {
            return await isolation.RunAsync<ILibraryErasureService, int>(
                position: 0,
                (erasure, token) => erasure.EraseAsync([spaceId], token),
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Erasing the folders and documents of vanished space {SpaceId} failed; "
                + "it is skipped and retried at the next pass.",
                spaceId);

            return 0;
        }
    }
}
