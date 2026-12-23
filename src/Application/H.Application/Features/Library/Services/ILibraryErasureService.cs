namespace Haversack.Application.Features.Library.Services;

public interface ILibraryErasureService
{
    Task<int> EraseAsync(IReadOnlyList<Guid> spaceIds, CancellationToken cancellationToken = default);
}
