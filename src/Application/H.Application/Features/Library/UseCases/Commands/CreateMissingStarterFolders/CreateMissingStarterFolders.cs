using System.Runtime.CompilerServices;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Haversack.Application.Features.Library.UseCases.Commands.CreateMissingStarterFolders;

public sealed record CreateMissingStarterFoldersCommand : ICommand<Result<int>>;

public sealed class CreateMissingStarterFoldersCommandHandler(
    ISpaceDirectory spaces,
    IFolderQueries folders,
    IIsolatedRegistrationRunner isolation,
    ILeaderLease lease,
    ILogger<CreateMissingStarterFoldersCommandHandler> logger)
    : ICommandHandler<CreateMissingStarterFoldersCommand, Result<int>>
{
    internal const int SpacesPerPage = 500;

    private const string _leaseName = "haversack.library.create-missing-starter-folders";

    public async ValueTask<Result<int>> Handle(
        CreateMissingStarterFoldersCommand command,
        CancellationToken cancellationToken)
    {
        int repaired = 0;

        await lease.TryRunExclusivelyAsync(
            _leaseName,
            async leaseToken => repaired = await RepairAsync(leaseToken),
            cancellationToken);

        return repaired;
    }

    private async Task<int> RepairAsync(CancellationToken cancellationToken)
    {
        int repaired = 0;

        await foreach (var page in PagesOfSpaces(cancellationToken))
        {
            foreach (var spaceId in await folders.FindSpacesWithoutUnsortedAsync(page, cancellationToken))
            {
                if (await TryCreateAsync(spaceId, cancellationToken))
                {
                    repaired++;
                }
            }
        }

        return repaired;
    }

    private async IAsyncEnumerable<IReadOnlyList<Guid>> PagesOfSpaces(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Guid? after = null;
        IReadOnlyList<Guid> page;

        do
        {
            page = await spaces.ListIdsAsync(after, SpacesPerPage, cancellationToken);

            if (page.Count > 0)
            {
                yield return page;
                after = page[^1];
            }
        }
        while (page.Count == SpacesPerPage);
    }

    private async Task<bool> TryCreateAsync(Guid spaceId, CancellationToken cancellationToken)
    {
        try
        {
            return await isolation.RunAsync<IStarterFolderService, bool>(
                position: 0,
                async (starterFolders, token) =>
                {
                    await starterFolders.CreateForSpaceAsync(spaceId, token);

                    return true;
                },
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
                "Giving space {SpaceId} its starter folders failed; it is skipped and retried at the next pass.",
                spaceId);

            return false;
        }
    }
}
