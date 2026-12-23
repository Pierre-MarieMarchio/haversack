using Haversack.Domain.Features.Library.Model.ValueObjects;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;

internal sealed class DocumentBlockRecord
{
    public Guid DocumentId { get; set; }

    public int Order { get; set; }

    public BlockType Type { get; set; }

    public string Content { get; set; } = string.Empty;
}
