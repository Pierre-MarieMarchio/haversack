using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Mapping;

internal interface ISpaceMapper
{
    Space ToAggregate(SpaceRecord record);

    SpaceRecord ToNewRecord(Space aggregate);

    void WriteTo(Space aggregate, SpaceRecord record);
}
