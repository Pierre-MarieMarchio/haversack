namespace Haversack.Application.Features.Library.Ports.DocumentTitleQueries;

public sealed record TitleMatches(IReadOnlyList<TitleMatch> Matches, int TotalCount);
