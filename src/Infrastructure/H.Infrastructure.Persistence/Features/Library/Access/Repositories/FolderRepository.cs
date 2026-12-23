using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Repositories;

internal sealed class FolderRepository(
    AppDbContext context,
    IFolderMapper mapper,
    IAggregateTracker<Folder, FolderRecord> tracker)
    : AggregateRepository<Folder, FolderRecord>(tracker, mapper.ToAggregate, record => record.Id), IFolderRepository
{
    public async Task<IReadOnlyList<Folder>> GetForSpacesAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default)
    {
        var records = await context.Set<FolderRecord>()
            .Where(record => spaceIds.Contains(record.SpaceId))
            .ToListAsync(cancellationToken);

        return LoadOrTrackAll(records);
    }

    public void Add(Folder aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        var record = mapper.ToNewRecord(aggregate);

        context.Set<FolderRecord>().Add(record);
        Tracker.Track(aggregate, record);
    }

    public void Remove(Folder aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        if (Tracker.FindRecord(aggregate.Id.Value) is not { } record)
        {
            return;
        }

        context.Set<FolderRecord>().Remove(record);
        Tracker.MarkRemoved(aggregate, record);
    }
}
