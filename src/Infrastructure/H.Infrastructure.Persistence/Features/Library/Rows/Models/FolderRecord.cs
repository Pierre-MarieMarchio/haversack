using Haversack.Domain.Core.Common.Abstractions;
using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

internal sealed class FolderRecord : IAuditable
{
    public Guid Id { get; set; }

    public Guid SpaceId { get; set; }

    public string Name { get; set; } = string.Empty;

    public FolderOrigin? Origin { get; set; }

    public int? Order { get; set; }

    public uint Version { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public DateTimeOffset? LastModifiedAt { get; set; }

    public Guid? LastModifiedBy { get; set; }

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
