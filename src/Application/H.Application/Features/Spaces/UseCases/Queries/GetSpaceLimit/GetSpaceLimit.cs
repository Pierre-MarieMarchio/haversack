using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Configuration.Options;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Application.Features.Spaces.Ports.SpaceUsageQueries;
using Mediator;
using Microsoft.Extensions.Options;

namespace Haversack.Application.Features.Spaces.UseCases.Queries.GetSpaceLimit;

public sealed record GetSpaceLimitQuery : IQuery<Result<SpaceLimitDto>>;

public sealed class GetSpaceLimitQueryHandler(
    ISpaceUsageQueries usageQueries,
    ICurrentUser currentUser,
    IOptions<SpacesOptions> options) : IQueryHandler<GetSpaceLimitQuery, Result<SpaceLimitDto>>
{
    public async ValueTask<Result<SpaceLimitDto>> Handle(
        GetSpaceLimitQuery query,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<SpaceLimitDto>();
        }

        int active = await usageQueries.CountActiveForOwnerAsync(userId.Value, cancellationToken);

        return new SpaceLimitDto(active, options.Value.MaxActiveSpaces);
    }
}
