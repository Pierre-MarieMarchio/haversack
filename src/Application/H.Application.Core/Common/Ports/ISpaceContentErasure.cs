namespace Haversack.Application.Core.Common.Ports;

public interface ISpaceContentErasure
{
    Task PrepareAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default);
}
