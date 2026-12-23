using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Queries;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Queries;

internal sealed class FolderQueries(AppDbContext context) : IFolderQueries
{
    public async Task<IReadOnlyList<FolderDto>> GetForSpaceAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default)
    {
        var documents = context.Set<DocumentRecord>();

        return await context.Set<FolderRecord>()
            .AsNoTracking()
            .Where(record => record.SpaceId == spaceId)
            // PostgreSQL sorts a null order last, which is where "Non classés" belongs.
            .OrderBy(record => record.Order)
            .ThenBy(record => record.Id)
            .Select(record => new FolderDto(
                record.Id,
                record.Name,
                record.Origin == FolderOrigin.Unsorted,
                documents.Count(document => document.SpaceId == spaceId && document.FolderId == record.Id)))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid spaceId,
        Guid folderId,
        CancellationToken cancellationToken = default) =>
        context.Set<FolderRecord>()
            .AsNoTracking()
            .AnyAsync(record => record.SpaceId == spaceId && record.Id == folderId, cancellationToken);

    public Task<Guid?> FindUnsortedAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default) =>
        context.Set<FolderRecord>()
            .AsNoTracking()
            .Where(record => record.SpaceId == spaceId && record.Origin == FolderOrigin.Unsorted)
            .Select(record => (Guid?)record.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> FindSpacesWithoutUnsortedAsync(
        IReadOnlyList<Guid> spaceIds,
        CancellationToken cancellationToken = default)
    {
        var sorted = await context.Set<FolderRecord>()
            .AsNoTracking()
            .Where(record => spaceIds.Contains(record.SpaceId) && record.Origin == FolderOrigin.Unsorted)
            .Select(record => record.SpaceId)
            .ToListAsync(cancellationToken);

        return [.. spaceIds.Except(sorted)];
    }

    public Task<IReadOnlyList<Guid>> ListSpaceIdsAsync(
        Guid? after,
        int limit,
        CancellationToken cancellationToken = default) =>
        context.Set<FolderRecord>()
            .AsNoTracking()
            .Select(record => record.SpaceId)
            .ToIdPageAsync(after, limit, cancellationToken);
}
