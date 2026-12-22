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

    public static Result<Versioned<SpaceResponse>> ToSpaceResponse(Result<Versioned<SpaceDto>> result) =>
        result.Map(value => new Versioned<SpaceResponse>(ToResponse(value.Value), value.Version));
}
