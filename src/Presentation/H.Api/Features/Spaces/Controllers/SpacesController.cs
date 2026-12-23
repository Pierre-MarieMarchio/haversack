using Haversack.Api.Common.Contracts;
using Haversack.Api.Common.Controllers;
using Haversack.Api.Common.Idempotency;
using Haversack.Api.Features.Spaces.Contracts.Mapping;
using Haversack.Api.Features.Spaces.Contracts.Requests;
using Haversack.Api.Features.Spaces.Contracts.Responses;
using Haversack.Application.Features.Spaces.UseCases.Commands.CreateSpace;
using Haversack.Application.Features.Spaces.UseCases.Queries.GetSpace;
using Haversack.Application.Features.Spaces.UseCases.Queries.GetSpaceLimit;
using Haversack.Application.Features.Spaces.UseCases.Queries.GetSpaces;
using Mediator;
using Microsoft.AspNetCore.Mvc;

namespace Haversack.Api.Features.Spaces.Controllers;

[Route("api/v{version:apiVersion}/spaces")]
[Asp.Versioning.ApiVersion("1.0")]
[ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(ProblemDetails))]
public sealed class SpacesController(
    ISender sender) : ApiControllerBase
{
    /// <summary>Lists the caller's own spaces, the last changed first unless sorted otherwise.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PagedResponse<SpaceSummaryResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    public async Task<ActionResult<PagedResponse<SpaceSummaryResponse>>> GetAll(
        [FromQuery] GetSpacesRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var query = new GetSpacesQuery(request.Paging, request.Page, request.PageSize, request.Cursor, request.Sort);

        return OkOrProblem(SpaceResponseMapping.ToPageResponse(await sender.Send(query, cancellationToken)));
    }

    /// <summary>Reads how many active spaces the caller has, out of how many.</summary>
    [HttpGet("limit")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SpaceLimitResponse))]
    public async Task<ActionResult<SpaceLimitResponse>> GetLimit(CancellationToken cancellationToken) =>
        OkOrProblem(SpaceResponseMapping.ToLimitResponse(await sender.Send(new GetSpaceLimitQuery(), cancellationToken)));

    /// <summary>Gets one space, and the <c>ETag</c> needed to change it.</summary>
    [HttpGet("{spaceId:guid}", Name = nameof(GetSpace))]
    [HttpHead("{spaceId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SpaceResponse))]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    public async Task<ActionResult<SpaceResponse>> GetSpace(Guid spaceId, CancellationToken cancellationToken) =>
        OkOrProblem(SpaceResponseMapping.ToSpaceResponse(await sender.Send(new GetSpaceQuery(spaceId), cancellationToken)));

    /// <summary>Creates a space; an <c>Idempotency-Key</c> header makes a retried request safe.</summary>
    [HttpPost]
    [Idempotent]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(SpaceResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status409Conflict, Type = typeof(ProblemDetails))]
    public async Task<ActionResult<SpaceResponse>> Create(
        [FromBody] CreateSpaceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var outcome = await sender.Send(new CreateSpaceCommand(request.Name, request.Description, request.GameSystem, request.Type), cancellationToken);
        var result = SpaceResponseMapping.ToSpaceResponse(outcome);

        return CreatedOrProblem(result, nameof(GetSpace), created => new { spaceId = created.Id });
    }
}
