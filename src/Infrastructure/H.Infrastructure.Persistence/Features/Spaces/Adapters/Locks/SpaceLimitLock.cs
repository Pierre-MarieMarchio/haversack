using System.Globalization;
using Haversack.Application.Features.Spaces.Ports.SpaceLimitLock;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Infrastructure.Persistence.Common.Leases;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Adapters.Locks;

internal sealed class SpaceLimitLock(TransactionLock transactionLock) : ISpaceLimitLock
{
    private const string _keyNamespace = "spaces.limit";

    public async Task<T> RunExclusivelyAsync<T>(
        UserId owner,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(work);

        try
        {
            return await transactionLock.RunExclusivelyAsync(KeyOf(owner), work, cancellationToken);
        }
        catch (TransactionLockTimeoutException exception)
        {
            throw new SpaceLimitLockTimeoutException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The owner's space limit lock was not obtained within {TransactionLock.WaitLimit.TotalSeconds:0} seconds."),
                exception);
        }
    }

    private static long KeyOf(UserId owner) =>
        AdvisoryLockKey.Of(string.Create(CultureInfo.InvariantCulture, $"{_keyNamespace}:{owner.Value:D}"));
}
