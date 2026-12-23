using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Spaces.Model.Errors;

namespace Haversack.Application.Features.Spaces.Model.Policies;

public static class SpaceLimitPolicy
{
    public static Result EnsureRoomFor(int active, int limit) =>
        active >= limit
            ? Result.Failure(SpaceErrors.LimitReached(limit))
            : Result.Success();
}
