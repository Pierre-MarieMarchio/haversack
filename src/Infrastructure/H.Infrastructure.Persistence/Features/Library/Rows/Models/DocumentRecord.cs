using Haversack.Domain.Core.Common.Abstractions;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

internal sealed class DocumentRecord : IAuditable
{
    public Guid Id { get; set; }

    public Guid SpaceId { get; set; }

    public Guid FolderId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string SearchTitle { get; } = string.Empty;

    public Visibility Visibility { get; set; }

    public int ContentFormat { get; set; }

    public ICollection<DocumentBlockRecord> Blocks { get; } = [];

    public uint Version { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? LastModifiedAt { get; set; }

    public Guid? LastModifiedBy { get; set; }

    public DateTimeOffset LastChangedAt { get; }

    void IAuditable.SetCreated(DateTimeOffset at, Guid? by)
    {
        CreatedAt = at;
        CreatedBy = by;
    }

    void IAuditable.SetLastModified(DateTimeOffset at, Guid? by)
    {
        LastModifiedAt = at;
        LastModifiedBy = by;
    }
}
