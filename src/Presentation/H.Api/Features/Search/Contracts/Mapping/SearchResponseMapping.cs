using Haversack.Api.Features.Search.Contracts.Responses;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.DocumentTitleQueries;

namespace Haversack.Api.Features.Search.Contracts.Mapping;

internal static class SearchResponseMapping
{
    public static Result<SearchResponse> ToSearchResponse(Result<TitleMatches> result) =>
        result.Map(matches => new SearchResponse([.. matches.Matches.Select(ToResponse)], matches.TotalCount));

    private static SearchResultResponse ToResponse(TitleMatch match) =>
        new(match.Id, match.Title, match.LastChangedAt);
}
