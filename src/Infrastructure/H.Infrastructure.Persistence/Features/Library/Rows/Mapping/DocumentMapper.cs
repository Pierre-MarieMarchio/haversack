using System.Text.Json;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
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
            record.Visibility,
            record.ContentFormat,
            record.Blocks
                .OrderBy(block => block.Order)
                .Select(block => new DocumentBlock(block.Type, new BlockContent(block.Content))));

        StoredStamps.ApplyTo(aggregate, record, record.Version, record.Id, "Document");

        return aggregate;
    }

    public DocumentRecord ToNewRecord(Document aggregate)
    {
        ArgumentNullException.ThrowIfNull(aggregate);

        var record = new DocumentRecord
        {
            Id = aggregate.Id.Value,
            SpaceId = aggregate.SpaceId,
            FolderId = aggregate.FolderId.Value,
            Title = aggregate.Title,
            Visibility = aggregate.Visibility,
            ContentFormat = aggregate.ContentFormat,

            Version = aggregate.Version,

            CreatedAt = aggregate.CreatedAt,
            CreatedBy = aggregate.CreatedBy,
            LastModifiedAt = aggregate.LastModifiedAt,
            LastModifiedBy = aggregate.LastModifiedBy,
        };

        ReconcileBlocks(aggregate, record);

        return record;
    }

    public void WriteTo(Document aggregate, DocumentRecord record)
    {
        ArgumentNullException.ThrowIfNull(aggregate);
        ArgumentNullException.ThrowIfNull(record);

        record.FolderId = aggregate.FolderId.Value;
        record.Title = aggregate.Title;
        record.Visibility = aggregate.Visibility;
        record.ContentFormat = aggregate.ContentFormat;

        ReconcileBlocks(aggregate, record);
    }

    private static void ReconcileBlocks(Document aggregate, DocumentRecord record)
    {
        var unmatched = record.Blocks.ToDictionary(row => row.Order);

        for (int order = 0; order < aggregate.Blocks.Count; order++)
        {
            var block = aggregate.Blocks[order];

            if (!unmatched.Remove(order, out var row))
            {
                record.Blocks.Add(new DocumentBlockRecord
                {
                    DocumentId = aggregate.Id.Value,
                    Order = order,
                    Type = block.Type,
                    Content = block.Content.Json,
                });
                continue;
            }

            row.Type = block.Type;

            // jsonb gives a text back with its keys reordered and spaced: another writing of a value is no change.
            if (!IsSameJson(row.Content, block.Content.Json))
            {
                row.Content = block.Content.Json;
            }
        }

        foreach (var orphan in unmatched.Values)
        {
            record.Blocks.Remove(orphan);
        }
    }

    private static bool IsSameJson(string stored, string written) =>
        JsonElement.DeepEquals(JsonElement.Parse(stored), JsonElement.Parse(written));
}
