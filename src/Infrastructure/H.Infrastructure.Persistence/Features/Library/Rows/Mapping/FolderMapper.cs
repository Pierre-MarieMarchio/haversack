using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;

internal sealed class FolderMapper : IFolderMapper
{
    public Folder ToAggregate(FolderRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var aggregate = Folder.Rehydrate(
            record.Id,
            record.SpaceId,
            record.Name,
            record.Origin,
            record.Order);

        StoredStamps.ApplyTo(aggregate, record, record.Version, record.Id, "Folder");

        return aggregate;
    }

    public FolderRecord ToNewRecord(Folder aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        return new FolderRecord
        {
            Id = aggregate.Id.Value,
            SpaceId = aggregate.SpaceId,
            Name = aggregate.Name,
            Origin = aggregate.Origin,
            Order = aggregate.Order,

            Version = aggregate.Version,

            CreatedAt = aggregate.CreatedAt,
            CreatedBy = aggregate.CreatedBy,
            LastModifiedAt = aggregate.LastModifiedAt,
            LastModifiedBy = aggregate.LastModifiedBy,
        };
    }

    public void WriteTo(Folder aggregate, FolderRecord record)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        ArgumentNullException.ThrowIfNull(record);

        record.Name = aggregate.Name;
        record.Origin = aggregate.Origin;
        record.Order = aggregate.Order;
    }
}
