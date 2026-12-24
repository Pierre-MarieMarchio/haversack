using System.Text.Json;
using Haversack.Api.Common.Controllers;
using Haversack.Api.Common.Hosting;
using Haversack.Api.Common.Idempotency;
using Haversack.Api.Features.Library.Contracts.Mapping;
using Haversack.Api.Features.Library.Contracts.Requests;
using Haversack.Api.Features.Library.Contracts.Responses;
using Haversack.Application.Features.Library.UseCases.Commands.CreateDocument;
using Haversack.Application.Features.Library.UseCases.Commands.RenameDocument;
using Haversack.Application.Features.Library.UseCases.Commands.SaveDocumentContent;
using Haversack.Application.Features.Library.UseCases.Queries.GetDocument;
using Haversack.Domain.Features.Library.Model.Entities;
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

    /// <summary>Changes the title of a document, and answers its <c>ETag</c>.</summary>
    [HttpPatch("{documentId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status409Conflict, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status412PreconditionFailed, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status428PreconditionRequired, Type = typeof(ProblemDetails))]
    public async Task<ActionResult> Rename(
        Guid spaceId,
        Guid documentId,
        [FromBody] RenameDocumentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ReadPrecondition(out var precondition, out bool requiresExistence) is { } refusal)
        {
            return refusal;
        }

        var command = new RenameDocumentCommand(spaceId, documentId, request.HasTitle, request.Title, precondition);
        var result = RequiringExistence(requiresExistence, await sender.Send(command, cancellationToken));

        return VersionedNoContentOrProblem(result);
    }

    /// <summary>Replaces the whole content of a document, and answers its new <c>ETag</c>.</summary>
    [HttpPut("{documentId:guid}/content")]
    [DocumentContentBodyLimit]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status409Conflict, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status412PreconditionFailed, Type = typeof(ProblemDetails))]
    [ProducesResponseType(StatusCodes.Status428PreconditionRequired, Type = typeof(ProblemDetails))]
    public async Task<ActionResult> SaveContent(
        Guid spaceId,
        Guid documentId,
        [FromBody] SaveDocumentContentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ReadPrecondition(out var precondition, out bool requiresExistence) is { } refusal)
        {
            return refusal;
        }

        var command = new SaveDocumentContentCommand(
            spaceId,
            documentId,
            request.ContentFormat,
            [.. request.Blocks.Select(ToContentBlock)],
            precondition);
        var result = RequiringExistence(requiresExistence, await sender.Send(command, cancellationToken));

        return VersionedNoContentOrProblem(result);
    }

    // A list may hold null, which binding lets through.
    private static SaveDocumentContentBlock ToContentBlock(DocumentBlockRequest? block) =>
        new(block?.Type, block is null ? null : TextOf(block.Content));

    // System.Text.Json throws for a content left out, and for one that is not UTF-8, which binding lets through.
    private static string? TextOf(JsonElement content)
    {
        try
        {
            return content.GetRawText();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    private sealed class DocumentContentBodyLimitAttribute : RequestBodyLimitAttribute
    {
        private const long _framingBytes = 64 * 1024;

        public override long MaxRequestBodyBytes(IServiceProvider services) => Document.ContentMaxBytes + _framingBytes;
    }
}
