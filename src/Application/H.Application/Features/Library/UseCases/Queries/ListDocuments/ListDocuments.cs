using Haversack.Application.Core.Common.Collections;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Model.Errors;
using Haversack.Application.Features.Library.Model.Policies;
using Haversack.Application.Features.Library.Ports.DocumentQueries;
using Haversack.Application.Features.Library.Ports.FolderQueries;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;
using Mediator;

namespace Haversack.Application.Features.Library.UseCases.Queries.ListDocuments;

public sealed record ListDocumentsQuery(
    Guid SpaceId,
    Guid FolderId,
    string? Paging,
    int? Page,
    int? PageSize,
    string? Cursor,
    string? Sort) : ICollectionQuery, IQuery<Result<PagedResult<DocumentSummaryDto>>>;

public sealed class ListDocumentsQueryHandler(
    ISpaceAccess spaceAccess,
    IFolderQueries folders,
    IDocumentQueries documents,
    ICurrentUser currentUser) : IQueryHandler<ListDocumentsQuery, Result<PagedResult<DocumentSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<DocumentSummaryDto>>> Handle(
        ListDocumentsQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<PagedResult<DocumentSummaryDto>>();
        }

        var access = await spaceAccess.RequireGameMasterAsync(userId.Value, query.SpaceId, cancellationToken);

        if (access.IsFailure)
        {
            return access.To<PagedResult<DocumentSummaryDto>>();
        }

        var bound = CollectionBinding.Bind(
            query,
            DocumentCollectionPolicy.Instance,
            () => Result.Success(DocumentFilter.None));

        if (bound.IsFailure)
        {
            return bound.To<PagedResult<DocumentSummaryDto>>();
        }

        if (!await folders.ExistsAsync(query.SpaceId, query.FolderId, cancellationToken))
        {
            return Result.Failure<PagedResult<DocumentSummaryDto>>(FolderErrors.FolderNotFound(query.FolderId));
        }

        return await documents.GetPageForFolderAsync(query.SpaceId, query.FolderId, bound.Value, cancellationToken);
    }
}
