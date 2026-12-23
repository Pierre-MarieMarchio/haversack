using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Infrastructure.Core.Common.Saving.Tracking;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;

internal sealed class DocumentMapper : IDocumentMapper
{
    public Document ToAggregate(DocumentRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var aggregate = Document.Rehydrate(
            record.Id,
            record.SpaceId,
            record.FolderId,
            record.Title,
            record.Visibility);

        StoredStamps.ApplyTo(aggregate, record, record.Version, record.Id, "Document");

        return aggregate;
    }

    public DocumentRecord ToNewRecord(Document aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        return new DocumentRecord
        {
            Id = aggregate.Id.Value,
            SpaceId = aggregate.SpaceId,
            FolderId = aggregate.FolderId.Value,
            Title = aggregate.Title,
            Visibility = aggregate.Visibility,

            Version = aggregate.Version,

            CreatedAt = aggregate.CreatedAt,
            CreatedBy = aggregate.CreatedBy,
            LastModifiedAt = aggregate.LastModifiedAt,
            LastModifiedBy = aggregate.LastModifiedBy,
        };
    }

    public void WriteTo(Document aggregate, DocumentRecord record)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        ArgumentNullException.ThrowIfNull(record);

        record.FolderId = aggregate.FolderId.Value;
        record.Title = aggregate.Title;
        record.Visibility = aggregate.Visibility;
    }
}
