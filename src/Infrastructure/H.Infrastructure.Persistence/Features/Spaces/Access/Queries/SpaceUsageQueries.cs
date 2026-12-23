using Haversack.Application.Features.Spaces.Ports.SpaceUsageQueries;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Access.Queries;

internal sealed class SpaceUsageQueries(AppDbContext context) : ISpaceUsageQueries
{
    public Task<int> CountActiveForOwnerAsync(UserId ownerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ownerId);

        // No space can be archived, trashed or personal yet, so every one of them is active.
        return context.Set<SpaceRecord>().CountAsync(record => record.OwnerId == ownerId.Value, cancellationToken);
    }
}
