using System.Globalization;
using Haversack.Application.Features.Library.Ports.SpaceDocumentLock;
using Haversack.Infrastructure.Persistence.Common.Leases;

namespace Haversack.Infrastructure.Persistence.Features.Library.Adapters.Locks;

internal sealed class SpaceDocumentLock(TransactionLock transactionLock) : ISpaceDocumentLock
{
    private const string _keyNamespace = "library.documents";

    public async Task<T> RunExclusivelyAsync<T>(
        Guid spaceId,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        try
        {
            return await transactionLock.RunExclusivelyAsync(KeyOf(spaceId), work, cancellationToken);
        }
        catch (TransactionLockTimeoutException exception)
        {
            throw new SpaceDocumentLockTimeoutException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The space's document limit lock was not obtained within {TransactionLock.WaitLimit.TotalSeconds:0} seconds."),
                exception);
        }
    }

    private static long KeyOf(Guid spaceId) =>
        AdvisoryLockKey.Of(string.Create(CultureInfo.InvariantCulture, $"{_keyNamespace}:{spaceId:D}"));
}
