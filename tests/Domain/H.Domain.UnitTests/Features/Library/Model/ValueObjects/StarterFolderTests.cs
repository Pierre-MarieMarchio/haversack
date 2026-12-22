using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.ValueObjects;

public sealed class StarterFolderTests
{
    [Fact]
    public void ASharedSpace_StartsWithFiveFolders_InTheOrderOfTheGameMaster() =>
        StarterFolder.OfASharedSpace.ShouldBe(
        [
            new StarterFolder(FolderOrigin.Characters, "Personnages", 1),
            new StarterFolder(FolderOrigin.Players, "Joueurs", 2),
            new StarterFolder(FolderOrigin.Scenarios, "Scénarios", 3),
            new StarterFolder(FolderOrigin.Notes, "Notes", 4),
            new StarterFolder(FolderOrigin.Unsorted, "Non classés", null),
        ]);
}
