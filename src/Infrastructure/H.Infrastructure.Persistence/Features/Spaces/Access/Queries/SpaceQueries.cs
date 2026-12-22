using System.Linq.Expressions;
using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Ports.SpaceQueries;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Queries;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Access.Queries;

internal sealed class SpaceQueries(AppDbContext context) : ISpaceQueries
{
    public Task<PagedResult<SpaceSummaryDto>> GetForOwnerAsync(
        UserId ownerId,
        FeaturePageRequest<SpaceFilter> request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ownerId);
        ArgumentNullException.ThrowIfNull(request);

        var owned = context.Set<SpaceRecord>()
            .AsNoTracking()
            .Where(record => record.OwnerId == ownerId.Value);

        return owned.ToPageAsync(request.Paging, request.Sort, SpaceSortMap.Table, _toSummary, cancellationToken);
    }

    public Task<Versioned<SpaceDto>?> GetAsync(
        UserId ownerId,
        Guid spaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ownerId);

        return context.Set<SpaceRecord>()
            .AsNoTracking()
            .Where(record => record.Id == spaceId && record.OwnerId == ownerId.Value)
            .Select(record => new Versioned<SpaceDto>(
                new SpaceDto(record.Id, record.Name, record.Description, record.GameSystem, record.Type, record.CreatedAt, record.LastModifiedAt),
                record.Version))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<IReadOnlyList<UserId>> ListDataOwnerIdsAsync(
        UserId? after,
        int limit,
        CancellationToken cancellationToken = default) =>
        context.Set<SpaceRecord>()
            .AsNoTracking()
            .Select(record => record.OwnerId)
            .ToOwnerIdPageAsync(after, limit, cancellationToken);

    private static readonly Expression<Func<SpaceRecord, SpaceSummaryDto>> _toSummary =
        record => new SpaceSummaryDto(record.Id, record.Name, record.Type);
}
