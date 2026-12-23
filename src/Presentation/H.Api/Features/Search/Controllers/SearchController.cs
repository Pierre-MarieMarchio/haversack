using Haversack.Api.Common.Controllers;
using Haversack.Api.Features.Search.Contracts.Mapping;
using Haversack.Api.Features.Search.Contracts.Requests;
using Haversack.Api.Features.Search.Contracts.Responses;
using Haversack.Application.Features.Search.Model.Dtos;
using Haversack.Application.Features.Search.Services;
using Microsoft.AspNetCore.Mvc;

namespace Haversack.Api.Features.Search.Controllers;

[Route("api/v{version:apiVersion}/spaces/{spaceId:guid}/search")]
[Asp.Versioning.ApiVersion("1.0")]
[ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(ProblemDetails))]
public sealed class SearchController(
    ISearchService searchService) : ApiControllerBase
{
    /// <summary>Finds documents of a space by a part of their title; a POST, so no address carries the text.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SearchResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ProblemDetails))]
    public async Task<ActionResult<SearchResponse>> Search(
        Guid spaceId,
        [FromBody] SearchRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var outcome = await searchService.SearchAsync(spaceId, new SearchQueryDto(request.Text), cancellationToken);

        return OkOrProblem(SearchResponseMapping.ToSearchResponse(outcome));
    }
}
