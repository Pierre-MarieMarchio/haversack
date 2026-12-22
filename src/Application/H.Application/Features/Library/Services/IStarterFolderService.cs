namespace Haversack.Application.Features.Library.Services;

public interface IStarterFolderService
{
    Task CreateForSpaceAsync(Guid spaceId, CancellationToken cancellationToken = default);
}
