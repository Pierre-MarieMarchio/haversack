using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Application.Features.Spaces.Ports.SpaceUsageQueries;

public interface ISpaceUsageQueries
{
    Task<int> CountActiveForOwnerAsync(UserId ownerId, CancellationToken cancellationToken = default);
}
