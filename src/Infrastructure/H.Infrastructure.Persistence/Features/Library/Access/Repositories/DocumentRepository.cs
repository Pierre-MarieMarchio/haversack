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
    public async Task<Document?> GetAsync(
        Guid spaceId,
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        if (Tracker.IsRemoved(documentId))
        {
            return null;
        }

        if (Tracker.Find(documentId) is { } alreadyLoaded)
        {
            return alreadyLoaded.SpaceId == spaceId ? alreadyLoaded : null;
        }

        var record = await context.Set<DocumentRecord>()
            .Include(document => document.Blocks)
            .FirstOrDefaultAsync(
                document => document.Id == documentId && document.SpaceId == spaceId,
                cancellationToken);

        return record is null ? null : LoadOrTrack(record);
    }

    public async Task<int> RemoveForSpacesAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default)
    {
        // Without their blocks, up to a mebibyte a document: the database deletes those with the row, and an
        // aggregate marked removed is never handed out.
        var records = await context.Set<DocumentRecord>()
            .Where(record => spaceIds.Contains(record.SpaceId))
            .ToListAsync(cancellationToken);

        var removed = records.Where(record => !Tracker.IsRemoved(record.Id)).ToList();

        foreach (var record in removed)
        {
            var aggregate = LoadOrTrack(record);

            context.Set<DocumentRecord>().Remove(record);
            Tracker.MarkRemoved(aggregate, record);
        }

        return removed.Count;
    }

    public void Add(Document aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        var record = mapper.ToNewRecord(aggregate);

        context.Set<DocumentRecord>().Add(record);
        Tracker.Track(aggregate, record);
    }
}
