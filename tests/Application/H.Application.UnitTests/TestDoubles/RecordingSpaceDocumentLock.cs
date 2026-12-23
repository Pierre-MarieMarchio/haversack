using Haversack.Application.Features.Library.Ports.SpaceDocumentLock;

namespace Haversack.Application.UnitTests.TestDoubles;

internal sealed class RecordingSpaceDocumentLock : ISpaceDocumentLock
{
    public bool TimesOut { get; init; }

    public bool ReplaysTheWork { get; init; }

    public Guid? HeldFor { get; private set; }

    public async Task<T> RunExclusivelyAsync<T>(
        Guid spaceId,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default)
    {
        if (TimesOut)
        {
            throw new SpaceDocumentLockTimeoutException();
        }

        HeldFor = spaceId;

        try
        {
            if (ReplaysTheWork)
            {
                await work(cancellationToken);
            }

            return await work(cancellationToken);
        }
        finally
        {
            HeldFor = null;
        }
    }
}
