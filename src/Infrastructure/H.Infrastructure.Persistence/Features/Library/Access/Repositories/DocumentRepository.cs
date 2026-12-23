using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Repositories;

internal sealed class DocumentRepository(
    AppDbContext context,
    IDocumentMapper mapper,
    IAggregateTracker<Document, DocumentRecord> tracker)
    : AggregateRepository<Document, DocumentRecord>(tracker, mapper.ToAggregate, record => record.Id), IDocumentRepository
{
    public async Task<IReadOnlyList<Document>> GetForSpacesAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default)
    {
        var records = await context.Set<DocumentRecord>()
            .Where(record => spaceIds.Contains(record.SpaceId))
            .ToListAsync(cancellationToken);

        return LoadOrTrackAll(records);
    }

    public void Add(Document aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        var record = mapper.ToNewRecord(aggregate);

        context.Set<DocumentRecord>().Add(record);
        Tracker.Track(aggregate, record);
    }

    public void Remove(Document aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        if (Tracker.FindRecord(aggregate.Id.Value) is not { } record)
        {
            return;
        }

        context.Set<DocumentRecord>().Remove(record);
        Tracker.MarkRemoved(aggregate, record);
    }
}
