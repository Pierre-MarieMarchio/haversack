using Haversack.Domain.Core.Common.Exceptions;

namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public static class FolderOriginNames
{
    public const int MaxLength = 20;

    public static string Of(FolderOrigin origin) => origin switch
    {
        FolderOrigin.Characters => "CHARACTERS",
        FolderOrigin.Players => "PLAYERS",
        FolderOrigin.Scenarios => "SCENARIOS",
        FolderOrigin.Notes => "NOTES",
        FolderOrigin.Unsorted => "UNSORTED",
        _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Unknown folder origin."),
    };

    public static FolderOrigin Parse(string name) =>
        Enum.GetValues<FolderOrigin>()
            .Where(origin => Of(origin) == name)
            .Cast<FolderOrigin?>()
            .SingleOrDefault()
        ?? throw new DomainException($"'{name}' is not a folder origin.");
}
