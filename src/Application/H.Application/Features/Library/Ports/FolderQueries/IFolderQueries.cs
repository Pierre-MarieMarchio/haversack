using Haversack.Application.Features.Library.Model.Dtos;

namespace Haversack.Application.Features.Library.Ports.FolderQueries;

public interface IFolderQueries
{
    Task<IReadOnlyList<FolderDto>> GetForSpaceAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(
        Guid spaceId,
        Guid folderId,
        CancellationToken cancellationToken = default);

    Task<Guid?> FindUnsortedAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> FindSpacesWithoutUnsortedAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> ListSpaceIdsAsync(
        Guid? after,
        int limit,
        CancellationToken cancellationToken = default);
}
