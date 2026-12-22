using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Errors;
using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Application.Features.Spaces.Ports.SpaceAccess;

public static class SpaceAccessExtensions
{
    public static async Task<Result<SpaceGrant>> RequireAsync(
        this ISpaceAccess spaceAccess,
        UserId userId,
        Guid spaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(spaceAccess);

        var grant = await spaceAccess.FindAsync(userId, spaceId, cancellationToken);

        return grant is null
            ? Result.Failure<SpaceGrant>(SpaceErrors.SpaceNotFound(spaceId))
            : grant;
    }

    public static async Task<Result<SpaceGrant>> RequireGameMasterAsync(
        this ISpaceAccess spaceAccess,
        UserId userId,
        Guid spaceId,
        CancellationToken cancellationToken = default)
    {
        var access = await spaceAccess.RequireAsync(userId, spaceId, cancellationToken);

        return access.IsSuccess && access.Value.Role != SpaceRole.Owner
            ? Result.Failure<SpaceGrant>(SpaceErrors.SpaceNotFound(spaceId))
            : access;
    }
}
