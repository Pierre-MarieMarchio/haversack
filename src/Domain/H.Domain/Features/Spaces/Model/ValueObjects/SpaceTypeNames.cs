using Haversack.Domain.Core.Common.Exceptions;

namespace Haversack.Domain.Features.Spaces.Model.ValueObjects;

public static class SpaceTypeNames
{
    public const int MaxLength = 20;

    public static string Of(SpaceType type) => type switch
    {
        SpaceType.Campaign => "CAMPAIGN",
        SpaceType.OneShot => "ONE_SHOT",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown space type."),
    };

    public static SpaceType? Find(string? name) =>
        Enum.GetValues<SpaceType>()
            .Where(type => Of(type) == name)
            .Cast<SpaceType?>()
            .SingleOrDefault();

    public static SpaceType Parse(string name) =>
        Find(name) ?? throw new DomainException($"'{name}' is not a space type.");
}
