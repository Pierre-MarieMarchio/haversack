using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Application.Features.Spaces.Ports.SpaceLimitLock;

public interface ISpaceLimitLock
{
    Task<T> RunExclusivelyAsync<T>(
        UserId owner,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default);
}
