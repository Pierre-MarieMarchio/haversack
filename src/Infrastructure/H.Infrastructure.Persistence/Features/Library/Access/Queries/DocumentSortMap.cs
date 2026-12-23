using Haversack.Application.Features.Library.Model.Dtos;
using Haversack.Application.Features.Library.Model.Policies;
using Haversack.Infrastructure.Persistence.Common.Queries;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Access.Queries;

internal static class DocumentSortMap
{
    public static SortTable<DocumentRecord, DocumentSummaryDto> Table { get; } =
        new SortTable<DocumentRecord, DocumentSummaryDto>(record => record.Id, summary => summary.Id)
            .OffsetOnly(DocumentCollectionPolicy.LastModifiedAtField, record => record.LastChangedAt);
}
