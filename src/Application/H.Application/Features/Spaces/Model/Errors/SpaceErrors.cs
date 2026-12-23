using Haversack.Application.Core.Common.Results;

namespace Haversack.Application.Features.Spaces.Model.Errors;

public static class SpaceErrors
{
    public static Error SpaceNotFound(Guid spaceId) => Error.NotFound(
        "space.notFound",
        $"No space with id '{spaceId}' was found.");

    public static Error LimitReached(int limit) => Error.Conflict(
        "space.limitReached",
        $"You have reached the limit of {limit} active spaces.");

    public static Error LimitBusy() => Error.Conflict(
        "space.limitBusy",
        "Another space of yours is being created. Try again in a moment.");
}
