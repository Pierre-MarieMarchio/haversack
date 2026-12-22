using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Repositories;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Access.Repositories;

internal sealed class SpaceRepository(
    AppDbContext context,
    ISpaceMapper mapper,
    IAggregateTracker<Space, SpaceRecord> tracker)
    : AggregateRepository<Space, SpaceRecord>(tracker, mapper.ToAggregate, record => record.Id), ISpaceRepository
{
    public async Task<IReadOnlyList<Space>> GetForOwnerAsync(
        UserId ownerId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ownerId);

        var records = await context.Set<SpaceRecord>()
            .Where(record => record.OwnerId == ownerId.Value)
            .ToListAsync(cancellationToken);

        return LoadOrTrackAll(records);
    }

    public void Add(Space aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        var record = mapper.ToNewRecord(aggregate);

        context.Set<SpaceRecord>().Add(record);
        Tracker.Track(aggregate, record);
    }

    public void Remove(Space aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        if (Tracker.FindRecord(aggregate.Id) is not { } record)
        {
            return;
        }

        context.Set<SpaceRecord>().Remove(record);
        Tracker.MarkRemoved(aggregate, record);
    }
}
