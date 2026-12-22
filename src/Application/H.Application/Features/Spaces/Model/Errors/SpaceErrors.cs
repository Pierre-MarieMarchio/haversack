using Haversack.Application.Core.Common.Results;

namespace Haversack.Application.Features.Spaces.Model.Errors;

public static class SpaceErrors
{
    public static Error SpaceNotFound(Guid spaceId) => Error.NotFound(
        "space.notFound",
        $"No space with id '{spaceId}' was found.");
}
