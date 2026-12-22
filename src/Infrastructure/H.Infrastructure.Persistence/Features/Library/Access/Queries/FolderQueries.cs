using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Queries;

internal sealed class FolderQueries(AppDbContext context) : IFolderQueries
{
    public async Task<IReadOnlyList<FolderDto>> GetForSpaceAsync(
        Guid spaceId,
        CancellationToken cancellationToken = default) =>
        await context.Set<FolderRecord>()
            .AsNoTracking()
            .Where(record => record.SpaceId == spaceId)
            // PostgreSQL sorts a null order last, which is where "Non classés" belongs.
            .OrderBy(record => record.Order)
            .ThenBy(record => record.Id)
            .Select(record => new FolderDto(record.Id, record.Name, record.Origin == FolderOrigin.Unsorted))
            .ToListAsync(cancellationToken);
}
