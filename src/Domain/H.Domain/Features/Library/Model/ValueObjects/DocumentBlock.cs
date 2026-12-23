using Haversack.Domain.Features.Library.Model.Entities;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public sealed record DocumentBlock(BlockType Type, BlockContent Content)
{
    public static bool FitInOneDocument(IEnumerable<DocumentBlock> blocks) =>
        blocks.Sum(block => block.Content.SizeInBytes) <= Document.ContentMaxBytes;
}
