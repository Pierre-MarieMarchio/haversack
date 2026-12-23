using FluentValidation;
using Haversack.Application.Core.Common.Ports;
using Haversack.Application.Core.Common.Results;
using Haversack.Application.Core.Common.Validation;
using Haversack.Application.Features.Library.Ports.DocumentTitleQueries;
using Haversack.Application.Features.Search.Model.Dtos;
using Haversack.Application.Features.Search.Model.Errors;
using Haversack.Application.Features.Spaces.Ports.SpaceAccess;

namespace Haversack.Application.Features.Search.Services;

internal sealed class SearchService(
    ISpaceAccess spaceAccess,
    IDocumentTitleQueries titles,
    IValidator<SearchQueryDto> validator,
    ICurrentUser currentUser) : ISearchService
{
    private const int _resultCount = 20;

    public async Task<Result<TitleMatches>> SearchAsync(
        Guid spaceId,
        SearchQueryDto query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var validation = await validator.EnsureValidAsync(query, cancellationToken);

        if (validation.IsFailure)
        {
            return validation.To<TitleMatches>();
        }

        var userId = currentUser.RequireUserId();

        if (userId.IsFailure)
        {
            return userId.To<TitleMatches>();
        }

        var access = await spaceAccess.RequireGameMasterAsync(userId.Value, spaceId, cancellationToken);

        if (access.IsFailure)
        {
            return access.To<TitleMatches>();
        }

        var matches = await titles.FindAsync(spaceId, query.Text.Trim(), _resultCount, cancellationToken);

        return matches is null
            ? Result.Failure<TitleMatches>(SearchErrors.NothingLeftToCompare)
            : matches;
    }
}
