namespace Haversack.Application.Features.Library.Services;

public interface IFolderErasureService
{
    Task<int> EraseAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default);
}
