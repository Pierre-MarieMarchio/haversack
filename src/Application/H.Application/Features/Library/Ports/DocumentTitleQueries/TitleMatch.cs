namespace Haversack.Application.Features.Library.Ports.DocumentTitleQueries;

public sealed record TitleMatch(Guid Id, string Title, DateTimeOffset LastChangedAt);
