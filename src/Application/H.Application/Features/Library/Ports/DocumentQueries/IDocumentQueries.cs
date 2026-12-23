using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Concurrency;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;

namespace Haversack.Application.Features.Library.Ports.DocumentQueries;

public interface IDocumentQueries
{
    Task<Versioned<DocumentDto>?> GetAsync(
        Guid spaceId,
        Guid documentId,
        CancellationToken cancellationToken = default);

    Task<int> CountForSpaceAsync(Guid spaceId, CancellationToken cancellationToken = default);

    Task<PagedResult<DocumentSummaryDto>> GetPageForFolderAsync(
        Guid spaceId,
        Guid folderId,
        FeaturePageRequest<DocumentFilter> request,
        CancellationToken cancellationToken = default);
}
