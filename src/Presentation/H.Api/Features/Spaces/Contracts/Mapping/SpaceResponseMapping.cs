using Haversack.Api.Common.Contracts;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;

namespace Haversack.Api.Features.Spaces.Contracts.Mapping;

internal static class SpaceResponseMapping
{
    public static SpaceResponse ToResponse(SpaceDto space)
    {
        ArgumentNullException.ThrowIfNull(space);

        return new SpaceResponse(space.Id, space.Name, space.Description, space.GameSystem, SpaceTypeNames.Of(space.Type), space.CreatedAt, space.LastModifiedAt);
    }

    public static SpaceSummaryResponse ToResponse(SpaceSummaryDto summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        return new SpaceSummaryResponse(summary.Id, summary.Name, SpaceTypeNames.Of(summary.Type));
    }

    public static Result<PagedResponse<SpaceSummaryResponse>> ToPageResponse(
        Result<PagedResult<SpaceSummaryDto>> result) =>
        result.Map(value => PagedResponse.From(value, ToResponse));

    public static Result<SpaceLimitResponse> ToLimitResponse(Result<SpaceLimitDto> result) =>
        result.Map(value => new SpaceLimitResponse(value.Active, value.Limit));

    public static Result<Versioned<SpaceResponse>> ToSpaceResponse(Result<Versioned<SpaceDto>> result) =>
        result.Map(value => new Versioned<SpaceResponse>(ToResponse(value.Value), value.Version));
}
