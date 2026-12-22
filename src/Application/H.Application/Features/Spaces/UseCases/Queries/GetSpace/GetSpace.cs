using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Model.Errors;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Haversack.Application.Features.Spaces.Ports.SpaceQueries;
using Mediator;

namespace Haversack.Application.Features.Spaces.UseCases.Queries.GetSpace;

public sealed record GetSpaceQuery(Guid SpaceId) : IQuery<Result<Versioned<SpaceDto>>>;

public sealed class GetSpaceQueryHandler(
    ISpaceAccess spaceAccess,
    ISpaceQueries queries,
    ICurrentUser currentUser) : IQueryHandler<GetSpaceQuery, Result<Versioned<SpaceDto>>>
{
    public async ValueTask<Result<Versioned<SpaceDto>>> Handle(
        GetSpaceQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<Versioned<SpaceDto>>();
        }

        var access = await spaceAccess.RequireAsync(userId.Value, query.SpaceId, cancellationToken);

        if (access.IsFailure)
        {
            return access.To<Versioned<SpaceDto>>();
        }

        var found = await queries.GetAsync(query.SpaceId, cancellationToken);

        return found is null
            ? Result.Failure<Versioned<SpaceDto>>(SpaceErrors.SpaceNotFound(query.SpaceId))
            : found;
    }
}
