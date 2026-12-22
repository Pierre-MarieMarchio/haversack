using Haversack.Application.Features.Library.Model.Dtos;

namespace Haversack.Application.Features.Library.Ports.FolderQueries;

public interface IFolderQueries
{
    Task<IReadOnlyList<FolderDto>> GetForSpaceAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default);
}
