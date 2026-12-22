using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Model.Policies;
using Haversack.Application.Features.Spaces.Ports.SpaceQueries;
using Mediator;

namespace Haversack.Application.Features.Spaces.UseCases.Queries.GetSpaces;

public sealed record GetSpacesQuery(
    string? Paging,
    int? Page,
    int? PageSize,
    string? Cursor,
    string? Sort) : ICollectionQuery, IQuery<Result<PagedResult<SpaceSummaryDto>>>
{
    public static GetSpacesQuery Offset(int? page, int? pageSize) => new(null, page, pageSize, null, null);
}

public sealed class GetSpacesQueryHandler(
    ISpaceQueries queries,
    ICurrentUser currentUser) : IQueryHandler<GetSpacesQuery, Result<PagedResult<SpaceSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<SpaceSummaryDto>>> Handle(
        GetSpacesQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<PagedResult<SpaceSummaryDto>>();
        }

        var bound = CollectionBinding.Bind(
            query,
            SpaceCollectionPolicy.Instance,
            () => Result.Success(SpaceFilter.None));

        if (bound.IsFailure)
        {
            return bound.To<PagedResult<SpaceSummaryDto>>();
        }

        return await queries.GetForOwnerAsync(userId.Value, bound.Value, cancellationToken);
    }
}
