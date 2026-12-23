using Haversack.Application.Core.Common.Results;
using Haversack.Application.Features.Library.Ports.DocumentTitleQueries;
using Haversack.Application.Features.Search.Model.Dtos;

namespace Haversack.Application.Features.Search.Services;

public interface ISearchService
{
    Task<Result<TitleMatches>> SearchAsync(
        Guid spaceId,
        SearchQueryDto query,
        CancellationToken cancellationToken = default);
}
