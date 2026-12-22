using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Model.Policies;
using Haversack.Infrastructure.Persistence.Common.Queries;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Access.Queries;

internal static class SpaceSortMap
{
    public static SortTable<SpaceRecord, SpaceSummaryDto> Table { get; } =
        new SortTable<SpaceRecord, SpaceSummaryDto>(record => record.Id, summary => summary.Id)
            .OffsetOnly(SpaceCollectionPolicy.LastModifiedAtField, record => record.LastChangedAt);
}
