using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Repositories;

internal sealed class DocumentRepository(
    AppDbContext context,
    IDocumentMapper mapper,
    IAggregateTracker<Document, DocumentRecord> tracker)
    : AggregateRepository<Document, DocumentRecord>(tracker, mapper.ToAggregate, record => record.Id), IDocumentRepository
{
    public void Add(Document aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        var record = mapper.ToNewRecord(aggregate);

        context.Set<DocumentRecord>().Add(record);
        Tracker.Track(aggregate, record);
    }
}
