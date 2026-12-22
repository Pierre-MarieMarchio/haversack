using System.Runtime.CompilerServices;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Library.Services;
using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Mediator;

namespace Haversack.Application.Features.Library.UseCases.Commands.EraseFoldersOfVanishedSpaces;

public sealed record EraseFoldersOfVanishedSpacesCommand : ICommand<Result<int>>;

public sealed class EraseFoldersOfVanishedSpacesCommandHandler(
    IFolderQueries queries,
    ISpaceDirectory spaces,
    IFolderErasureService erasure,
    IUnitOfWork unitOfWork,
    ILeaderLease lease) : ICommandHandler<EraseFoldersOfVanishedSpacesCommand, Result<int>>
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
            var vanished = page.Except(existing).ToList();

            if (vanished.Count > 0)
            {
                erased += await EraseFoldersOfAsync(vanished, cancellationToken);
            }
        }

        return erased;
    }

    private async Task<int> EraseFoldersOfAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken)
    {
        int erased = await erasure.PrepareAsync(spaceIds, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return erased;
    }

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
}
