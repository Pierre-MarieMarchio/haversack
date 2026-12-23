using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;

internal interface IDocumentMapper
{
    Document ToAggregate(DocumentRecord record);

    DocumentRecord ToNewRecord(Document aggregate);

    void WriteTo(Document aggregate, DocumentRecord record);
}
