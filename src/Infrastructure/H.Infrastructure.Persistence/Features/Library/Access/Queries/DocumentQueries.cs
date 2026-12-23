using System.Linq.Expressions;
using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Queries;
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
            // One query, so that the version answered as the ETag and the blocks are those of one state.
            .AsSingleQuery()
            .Where(record => record.SpaceId == spaceId && record.Id == documentId)
            .Select(record => new Versioned<DocumentDto>(
                new DocumentDto(
                    record.Id,
                    record.FolderId,
                    record.Title,
                    record.CreatedAt,
                    record.LastModifiedAt,
                    record.ContentFormat,
                    record.Blocks
                        .OrderBy(block => block.Order)
                        .Select(block => new DocumentBlockDto(block.Type, block.Content))
                        .ToList()),
                record.Version))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountForSpaceAsync(Guid spaceId, CancellationToken cancellationToken = default) =>
        context.Set<DocumentRecord>().CountAsync(record => record.SpaceId == spaceId, cancellationToken);

    public Task<PagedResult<DocumentSummaryDto>> GetPageForFolderAsync(
        Guid spaceId,
        Guid folderId,
        FeaturePageRequest<DocumentFilter> request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var inFolder = context.Set<DocumentRecord>()
            .AsNoTracking()
            .Where(record => record.SpaceId == spaceId && record.FolderId == folderId);

        return inFolder.ToPageAsync(request.Paging, request.Sort, DocumentSortMap.Table, _toSummary, cancellationToken);
    }

    private static readonly Expression<Func<DocumentRecord, DocumentSummaryDto>> _toSummary =
        record => new DocumentSummaryDto(record.Id, record.Title, record.CreatedAt, record.LastModifiedAt);
}
