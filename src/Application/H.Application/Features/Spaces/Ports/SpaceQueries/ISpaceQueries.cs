using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Application.Features.Spaces.Ports.SpaceQueries;

public interface ISpaceQueries
{
    Task<PagedResult<SpaceSummaryDto>> GetForOwnerAsync(
        UserId ownerId,
        FeaturePageRequest<SpaceFilter> request,
        CancellationToken cancellationToken = default);

    Task<Versioned<SpaceDto>?> GetAsync(
        UserId ownerId,
        Guid spaceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserId>> ListDataOwnerIdsAsync(
        UserId? after,
        int limit,
        CancellationToken cancellationToken = default);
}
