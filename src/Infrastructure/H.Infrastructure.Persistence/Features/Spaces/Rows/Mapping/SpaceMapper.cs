using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Mapping;

internal sealed class SpaceMapper : ISpaceMapper
{
    public Space ToAggregate(SpaceRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var aggregate = Space.Rehydrate(
            record.Id,
            UserId.Create(record.OwnerId),
            record.Type,
            new SpaceContent(
                record.Name,
                record.Description,
                record.GameSystem));

        StoredStamps.ApplyTo(aggregate, record, record.Version, record.Id, "Space");

        return aggregate;
    }

    public SpaceRecord ToNewRecord(Space aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        return new SpaceRecord
        {
            Id = aggregate.Id,
            OwnerId = aggregate.OwnerId.Value,
            Name = aggregate.Name,
            Description = aggregate.Description,
            GameSystem = aggregate.GameSystem,
            Type = aggregate.Type,

            Version = aggregate.Version,

            CreatedAt = aggregate.CreatedAt,
            CreatedBy = aggregate.CreatedBy,
            LastModifiedAt = aggregate.LastModifiedAt,
            LastModifiedBy = aggregate.LastModifiedBy,
        };
    }

    public void WriteTo(Space aggregate, SpaceRecord record)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        ArgumentNullException.ThrowIfNull(record);

        record.Name = aggregate.Name;
        record.Description = aggregate.Description;
        record.GameSystem = aggregate.GameSystem;
        record.Type = aggregate.Type;
    }
}
