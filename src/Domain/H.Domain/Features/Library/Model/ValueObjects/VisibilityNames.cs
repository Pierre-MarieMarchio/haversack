using Haversack.Domain.Core.Common.Exceptions;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public static class VisibilityNames
{
    public const int MaxLength = 20;

    public static string Of(Visibility visibility) => visibility switch
    {
        Visibility.GmOnly => "GM_ONLY",
        _ => throw new ArgumentOutOfRangeException(nameof(visibility), visibility, "Unknown visibility."),
    };

    public static Visibility Parse(string name) =>
        Enum.GetValues<Visibility>()
            .Where(visibility => Of(visibility) == name)
            .Cast<Visibility?>()
            .SingleOrDefault()
        ?? throw new DomainException($"'{name}' is not a visibility.");
}
