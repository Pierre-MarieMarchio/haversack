using Haversack.Api.Common.Contracts;
using Haversack.Api.Common.Controllers;
using Haversack.Api.Features.Library.Contracts.Mapping;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Application.Features.Library.UseCases.Queries.ListDocuments;
using Haversack.Application.Features.Library.UseCases.Queries.ListFolders;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Haversack.Api.Features.Library.Controllers;

[Route("api/v{version:apiVersion}/spaces/{spaceId:guid}/folders")]
[Asp.Versioning.ApiVersion("1.0")]
[ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(ProblemDetails))]
public sealed class FoldersController(
    ISender sender) : ApiControllerBase
{
    /// <summary>Lists the folders of a space.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(FoldersResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    public async Task<ActionResult<FoldersResponse>> ListFolders(Guid spaceId, CancellationToken cancellationToken) =>
        OkOrProblem(FolderResponseMapping.ToFoldersResponse(await sender.Send(new ListFoldersQuery(spaceId), cancellationToken)));

    /// <summary>Lists the documents of one folder, the last changed first unless sorted otherwise.</summary>
    [HttpGet("{folderId:guid}/documents")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResponse<DocumentSummaryResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    public async Task<ActionResult<PagedResponse<DocumentSummaryResponse>>> ListDocuments(
        Guid spaceId,
        Guid folderId,
        [FromQuery] ListDocumentsRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var query = new ListDocumentsQuery(spaceId, folderId, request.Paging, request.Page, request.PageSize, request.Cursor, request.Sort);

        return OkOrProblem(DocumentResponseMapping.ToPageResponse(await sender.Send(query, cancellationToken)));
    }
}
