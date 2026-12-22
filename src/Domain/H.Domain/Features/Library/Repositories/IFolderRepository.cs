using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Domain.Features.Library.Repositories;

public interface IFolderRepository
{
    Task<IReadOnlyList<Folder>> GetForSpacesAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default);

    void Add(Folder aggregate);

    void Remove(Folder aggregate);
}
