using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Queries;

internal sealed class DocumentQueries(AppDbContext context) : IDocumentQueries
{
    public Task<Versioned<DocumentDto>?> GetAsync(
        Guid spaceId,
        Guid documentId,
        CancellationToken cancellationToken = default) =>
        context.Set<DocumentRecord>()
            .AsNoTracking()
            .Where(record => record.SpaceId == spaceId && record.Id == documentId)
            .Select(record => new Versioned<DocumentDto>(
                new DocumentDto(record.Id, record.FolderId, record.Title, record.CreatedAt, record.LastModifiedAt),
                record.Version))
            .FirstOrDefaultAsync(cancellationToken);
}
