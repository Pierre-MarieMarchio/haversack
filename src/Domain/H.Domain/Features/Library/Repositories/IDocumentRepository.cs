using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Domain.Features.Library.Repositories;

public interface IDocumentRepository
{
    Task<Document?> GetAsync(Guid spaceId, Guid documentId, CancellationToken cancellationToken = default);

    Task<int> RemoveForSpacesAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default);

    void Add(Document aggregate);
}
