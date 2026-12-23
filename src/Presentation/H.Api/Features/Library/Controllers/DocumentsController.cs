using Haversack.Api.Common.Controllers;
using Haversack.Api.Common.Idempotency;
using Haversack.Api.Features.Library.Contracts.Mapping;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Application.Features.Library.UseCases.Commands.CreateDocument;
using Haversack.Application.Features.Library.UseCases.Queries.GetDocument;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Haversack.Api.Features.Library.Controllers;

[Route("api/v{version:apiVersion}/spaces/{spaceId:guid}/documents")]
[Asp.Versioning.ApiVersion("1.0")]
[ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(ProblemDetails))]
public sealed class DocumentsController(
    ISender sender) : ApiControllerBase
{
    /// <summary>Gets one document of a space, and the <c>ETag</c> needed to change it.</summary>
    [HttpGet("{documentId:guid}", Name = nameof(GetDocument))]
    [HttpHead("{documentId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(DocumentResponse))]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    public async Task<ActionResult<DocumentResponse>> GetDocument(
        Guid spaceId,
        Guid documentId,
        CancellationToken cancellationToken) =>
        OkOrProblem(DocumentResponseMapping.ToDocumentResponse(
            await sender.Send(new GetDocumentQuery(spaceId, documentId), cancellationToken)));

    /// <summary>Creates a document; an <c>Idempotency-Key</c> header makes a retried request safe.</summary>
    [HttpPost]
    [Idempotent]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(DocumentResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status409Conflict, Type = typeof(ProblemDetails))]
    public async Task<ActionResult<DocumentResponse>> Create(
        Guid spaceId,
        [FromBody] CreateDocumentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var outcome = await sender.Send(new CreateDocumentCommand(spaceId, request.FolderId, request.Title), cancellationToken);
        var result = DocumentResponseMapping.ToDocumentResponse(outcome);

        return CreatedOrProblem(result, nameof(GetDocument), created => new { spaceId, documentId = created.Id });
    }
}
