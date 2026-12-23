using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Domain.Features.Library.Repositories;

public interface IDocumentRepository
{
    Task<IReadOnlyList<Document>> GetForSpacesAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default);

    void Add(Document aggregate);

    void Remove(Document aggregate);
}
