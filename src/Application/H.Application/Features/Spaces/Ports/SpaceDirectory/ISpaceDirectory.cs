namespace Haversack.Application.Features.Spaces.Ports.SpaceDirectory;

/// <summary>The spaces as a whole, for a recurring pass: it has no caller to check.</summary>
public interface ISpaceDirectory
{
    Task<IReadOnlyList<Guid>> ListIdsAsync(
        Guid? after,
        int limit,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> FindExistingAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default);
}
