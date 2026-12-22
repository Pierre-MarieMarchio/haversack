using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;

namespace Haversack.Domain.Features.Spaces.Repositories;

public interface ISpaceRepository
{
    Task<IReadOnlyList<Space>> GetForOwnerAsync(
        UserId ownerId,
        CancellationToken cancellationToken);

    void Add(Space aggregate);

    void Remove(Space aggregate);
}
