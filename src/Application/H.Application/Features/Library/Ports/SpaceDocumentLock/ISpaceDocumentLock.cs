namespace Haversack.Application.Features.Library.Ports.SpaceDocumentLock;

public interface ISpaceDocumentLock
{
    Task<T> RunExclusivelyAsync<T>(
        Guid spaceId,
        Func<CancellationToken, Task<T>> work,
        CancellationToken cancellationToken = default);
}
