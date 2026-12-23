namespace Haversack.Application.Features.Library.Ports.DocumentTitleQueries;

public interface IDocumentTitleQueries
{
    /// <summary>
    /// The first <paramref name="count"/> documents of the space whose title holds <paramref name="text"/>, both
    /// compared simplified, or <c>null</c> when nothing is left of the text once simplified.
    /// </summary>
    Task<TitleMatches?> FindAsync(
        Guid spaceId,
        string text,
        int count,
        CancellationToken cancellationToken = default);
}
