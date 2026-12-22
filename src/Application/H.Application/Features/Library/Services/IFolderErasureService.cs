namespace Haversack.Application.Features.Library.Services;

public interface IFolderErasureService
{
    Task<int> PrepareAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default);
}
