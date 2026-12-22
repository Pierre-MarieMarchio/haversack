using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Features.Spaces.Model.Dtos;
using Haversack.Domain.Features.Spaces.Model.Entities;

namespace Haversack.Application.Features.Spaces.Model.Mapping;

internal static class SpaceDtoMapping
{
    public static Versioned<SpaceDto> Detail(Space space)
    {
        ArgumentNullException.ThrowIfNull(space);

        var detail = new SpaceDto(
            space.Id,
            space.Name,
            space.Description,
            space.GameSystem,
            space.Type,
            space.CreatedAt,
            space.LastModifiedAt);

        return new Versioned<SpaceDto>(detail, space.Version);
    }
}
