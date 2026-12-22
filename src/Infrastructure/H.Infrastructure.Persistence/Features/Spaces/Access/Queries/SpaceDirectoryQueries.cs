using Haversack.Application.Features.Spaces.Ports.SpaceDirectory;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Queries;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Access.Queries;

internal sealed class SpaceDirectoryQueries(AppDbContext context) : ISpaceDirectory
{
    public Task<IReadOnlyList<Guid>> ListIdsAsync(
        Guid? after,
        int limit,
        CancellationToken cancellationToken = default) =>
        context.Set<SpaceRecord>()
            .AsNoTracking()
            .Select(record => record.Id)
            .ToIdPageAsync(after, limit, cancellationToken);

    public async Task<IReadOnlyList<Guid>> FindExistingAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default) =>
        await context.Set<SpaceRecord>()
            .AsNoTracking()
            .Where(record => spaceIds.Contains(record.Id))
            .Select(record => record.Id)
            .ToListAsync(cancellationToken);
}
