using Haversack.Application.Features.Spaces.Ports.SpaceLimitLock;
using Haversack.Domain.Core.Common.Primitives;

namespace Haversack.Application.UnitTests.TestDoubles;

internal sealed class RecordingSpaceLimitLock : ISpaceLimitLock
{
    public bool TimesOut { get; init; }

    public UserId? HeldFor { get; private set; }

    public async Task<T> RunExclusivelyAsync<T>(
        UserId owner,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        if (TimesOut)
        {
            throw new SpaceLimitLockTimeoutException();
        }

        HeldFor = owner;

        try
        {
            return await work(cancellationToken);
        }
        finally
        {
            HeldFor = null;
        }
    }
}
