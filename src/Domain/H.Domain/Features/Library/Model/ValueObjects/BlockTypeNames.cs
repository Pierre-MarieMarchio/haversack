using Haversack.Domain.Core.Common.Exceptions;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public static class BlockTypeNames
{
    public const int MaxLength = 20;

    public static string Of(BlockType type) => type switch
    {
        BlockType.Text => "TEXT",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown block type."),
    };

    public static BlockType? Find(string? name) =>
        Enum.GetValues<BlockType>()
            .Where(type => Of(type) == name)
            .Cast<BlockType?>()
            .SingleOrDefault();

    public static BlockType Parse(string name) =>
        Find(name) ?? throw new DomainException($"'{name}' is not a block type.");
}
