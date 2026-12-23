using Haversack.Application.Features.Library.Ports.DocumentTitleQueries;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Queries;

internal sealed class DocumentTitleQueries(AppDbContext context) : IDocumentTitleQueries
{
    public async Task<TitleMatches?> FindAsync(
        Guid spaceId,
        string text,
        int count,
        CancellationToken cancellationToken = default)
    {
        string simplified = await context.Database
            .SqlQuery<string>($"SELECT library.simplify_title({text}) AS \"Value\"")
            .SingleAsync(cancellationToken);

        // Every title holds the empty text.
        if (simplified.Length == 0)
        {
            return null;
        }

        var matching = context.Set<DocumentRecord>()
            .AsNoTracking()
            .Where(record => record.SpaceId == spaceId && record.SearchTitle.Contains(simplified));

        var firstMatches = await matching
            .OrderBy(record => record.SearchTitle)
            .ThenBy(record => record.Id)
            .Take(count)
            .Select(record => new TitleMatch(record.Id, record.Title, record.LastChangedAt))
            .ToListAsync(cancellationToken);

        return new TitleMatches(firstMatches, await matching.CountAsync(cancellationToken));
    }
}
