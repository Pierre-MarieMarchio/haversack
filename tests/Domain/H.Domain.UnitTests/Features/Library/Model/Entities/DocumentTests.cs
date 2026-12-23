using Haversack.Domain.Core.Common.Exceptions;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Shouldly;
using Xunit;

namespace Haversack.Domain.UnitTests.Features.Library.Model.Entities;

public sealed class DocumentTests
{
    private static readonly Guid _spaceId = Guid.CreateVersion7();

    private static readonly FolderId _folderId = FolderId.New();

    [Fact]
    public void Create_MakesADocumentOfTheSpaceInTheFolder()
    {
        var document = Create("Alpha");

        document.Id.Value.ShouldNotBe(Guid.Empty);
        document.SpaceId.ShouldBe(_spaceId);
        document.FolderId.ShouldBe(_folderId);
        document.Title.ShouldBe("Alpha");
    }

    [Fact]
    public void Create_MakesADocumentTheGameMasterAloneReads() =>
        Create("Alpha").Visibility.ShouldBe(Visibility.GmOnly);

    [Fact]
    public void Create_TrimsTheTitle() => Create("  Alpha  ").Title.ShouldBe("Alpha");

    [Fact]
    public void Create_AcceptsATitleOf500CharactersOnceTrimmed()
    {
        string title = new('a', 500);

        Create($"  {title}  ").Title.ShouldBe(title);
    }

    [Fact]
    public void Create_RefusesATitleOf501Characters() =>
        Should.Throw<DomainException>(() => Create(new string('a', 501)));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_RefusesADocumentWithoutATitle(string? title) =>
        Should.Throw<DomainException>(() => Create(title!));

    [Fact]
    public void Rehydrate_KeepsWhatWasStored_EvenOverTheCurrentLimit()
    {
        var id = Guid.CreateVersion7();
        var folderId = Guid.CreateVersion7();
        string stored = new('a', 501);

        var document = Document.Rehydrate(id, _spaceId, folderId, stored, Visibility.GmOnly);

        document.Id.Value.ShouldBe(id);
        document.FolderId.Value.ShouldBe(folderId);
        document.Title.ShouldBe(stored);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Rehydrate_RefusesAnEmptyIdentifier(bool noDocument, bool noFolder) =>
        Should.Throw<DomainException>(() => Document.Rehydrate(
            noDocument ? Guid.Empty : Guid.CreateVersion7(),
            _spaceId,
            noFolder ? Guid.Empty : Guid.CreateVersion7(),
            "Alpha",
            Visibility.GmOnly));

    private static Document Create(string title) => Document.Create(_spaceId, _folderId, title);
}
