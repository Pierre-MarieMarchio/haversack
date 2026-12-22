using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Repositories;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Repositories;

internal sealed class FolderRepository(
    AppDbContext context,
    IFolderMapper mapper,
    IAggregateTracker<Folder, FolderRecord> tracker)
    : AggregateRepository<Folder, FolderRecord>(tracker, mapper.ToAggregate, record => record.Id), IFolderRepository
{
    public void Add(Folder aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        var record = mapper.ToNewRecord(aggregate);

        context.Set<FolderRecord>().Add(record);
        Tracker.Track(aggregate, record);
    }
}
