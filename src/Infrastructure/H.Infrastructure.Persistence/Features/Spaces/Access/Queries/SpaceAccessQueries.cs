using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Access.Queries;

internal sealed class SpaceAccessQueries(AppDbContext context) : ISpaceAccess
{
    public async Task<SpaceGrant?> FindAsync(
        UserId userId,
        Guid spaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userId);

        var isOwner = await context.Set<SpaceRecord>()
            .AsNoTracking()
            .AnyAsync(record => record.Id == spaceId && record.OwnerId == userId.Value, cancellationToken);

        return isOwner ? new SpaceGrant(SpaceRole.Owner) : null;
    }
}
