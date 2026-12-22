using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Application.Features.Spaces.Ports.SpaceAccess;

public interface ISpaceAccess
{
    Task<SpaceGrant?> FindAsync(
        UserId userId,
        Guid spaceId,
        CancellationToken cancellationToken = default);
}
