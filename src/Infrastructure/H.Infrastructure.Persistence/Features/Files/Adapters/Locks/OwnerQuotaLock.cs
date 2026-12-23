using System.Globalization;
using Haversack.Application.Features.Files.Ports.OwnerQuotaLock;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Files.Model.ValueObjects;
using Haversack.Infrastructure.Persistence.Common.Leases;

namespace Haversack.Infrastructure.Persistence.Features.Files.Adapters.Locks;

internal sealed class OwnerQuotaLock(TransactionLock transactionLock) : IOwnerQuotaLock
{
    private const string _keyNamespace = "files.quota";

    public async Task<T> RunExclusivelyAsync<T>(
        UserId owner,
        FileCategory category,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(category);
        ArgumentNullException.ThrowIfNull(work);

        try
        {
            return await transactionLock.RunExclusivelyAsync(KeyOf(owner, category), work, cancellationToken);
        }
        catch (TransactionLockTimeoutException exception)
        {
            throw new OwnerQuotaLockTimeoutException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The owner's quota lock was not obtained within {TransactionLock.WaitLimit.TotalSeconds:0} seconds."),
                exception);
        }
    }

    internal static long KeyOf(UserId owner, FileCategory category) =>
        AdvisoryLockKey.Of(string.Create(
            CultureInfo.InvariantCulture,
            $"{_keyNamespace}:{owner.Value:D}:{category.Value}"));
}
