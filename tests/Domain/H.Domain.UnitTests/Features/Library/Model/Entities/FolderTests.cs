using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.Entities;

public sealed class FolderTests
{
    private static readonly Guid _spaceId = Guid.CreateVersion7();

    [Fact]
    public void TheNameLimit_IsThatOfTheRules() => Folder.NameMaxLength.ShouldBe(200);

    [Fact]
    public void CreateInitial_MakesTheStarterAFolderOfTheSpace()
    {
        var folder = Folder.CreateInitial(_spaceId, new StarterFolder(FolderOrigin.Notes, "  Notes  ", 4));

        folder.Id.ShouldNotBe(Guid.Empty);
        folder.SpaceId.ShouldBe(_spaceId);
        folder.Name.ShouldBe("Notes");
        folder.Origin.ShouldBe(FolderOrigin.Notes);
        folder.Order.ShouldBe(4);
        folder.IsUnsorted.ShouldBeFalse();
    }

    [Fact]
    public void OnlyTheFolderOfUnsortedOrigin_IsUnsorted() =>
        Create("Non classés", FolderOrigin.Unsorted).IsUnsorted.ShouldBeTrue();

    [Fact]
    public void CreateInitial_AcceptsANameAtTheLimitOnceTrimmed()
    {
        string name = new('a', Folder.NameMaxLength);

        Create($"  {name}  ").Name.ShouldBe(name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void CreateInitial_RefusesAFolderWithoutAName(string? name) =>
        Should.Throw<DomainException>(() => Create(name!));

    [Fact]
    public void CreateInitial_RefusesANameOverTheLimit() =>
        Should.Throw<DomainException>(() => Create(new string('a', Folder.NameMaxLength + 1)));

    [Fact]
    public void Rehydrate_KeepsWhatWasStored_EvenOverTheCurrentLimit()
    {
        string stored = new('a', Folder.NameMaxLength + 1);

        var folder = Folder.Rehydrate(Guid.CreateVersion7(), _spaceId, stored, null, 5);

        folder.Name.ShouldBe(stored);
        folder.Origin.ShouldBeNull();
        folder.IsUnsorted.ShouldBeFalse();
    }

    [Fact]
    public void Rehydrate_RefusesAnEmptyId() =>
        Should.Throw<DomainException>(() => Folder.Rehydrate(Guid.Empty, _spaceId, "Alpha", null, 5));

    private static Folder Create(string name, FolderOrigin origin = FolderOrigin.Notes) =>
        Folder.CreateInitial(_spaceId, new StarterFolder(origin, name, null));
}
