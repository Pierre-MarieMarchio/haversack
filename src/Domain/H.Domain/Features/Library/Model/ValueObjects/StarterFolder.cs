namespace Haversack.Domain.Features.Library.Model.ValueObjects;

public sealed record StarterFolder(FolderOrigin Origin, string Name, int? Order)
{
    public static IReadOnlyList<StarterFolder> OfASharedSpace { get; } =
    [
        new(FolderOrigin.Characters, "Personnages", 1),
        new(FolderOrigin.Players, "Joueurs", 2),
        new(FolderOrigin.Scenarios, "Scénarios", 3),
        new(FolderOrigin.Notes, "Notes", 4),
        new(FolderOrigin.Unsorted, "Non classés", null),
    ];
}
