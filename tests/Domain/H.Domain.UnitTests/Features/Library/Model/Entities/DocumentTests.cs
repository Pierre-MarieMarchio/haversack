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
    public void Create_MakesAnEmptyDocumentOfTheCurrentContentFormat()
    {
        var document = Create("Alpha");

        document.ContentFormat.ShouldBe(1);
        document.Blocks.ShouldBeEmpty();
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
    public void Rename_TakesTheNewTitleWithoutItsEdgeSpaces()
    {
        var document = Create("Alpha");

        document.Rename("  Beta  ");

        document.Title.ShouldBe("Beta");
    }

    [Fact]
    public void Rename_AcceptsATitleOf500CharactersOnceTrimmed()
    {
        var document = Create("Alpha");
        string title = new('a', 500);

        document.Rename($"  {title}  ");

        document.Title.ShouldBe(title);
    }

    public static TheoryData<string?> RefusedNewTitles => new() { string.Empty, "   ", (string?)null, new string('a', 501) };

    [Theory]
    [MemberData(nameof(RefusedNewTitles))]
    public void Rename_RefusesATitleThatIsBlankOrOver500Characters_AndKeepsTheOneItHad(string? title)
    {
        var document = Create("Alpha");

        Should.Throw<DomainException>(() => document.Rename(title!));

        document.Title.ShouldBe("Alpha");
    }

    [Fact]
    public void Rehydrate_KeepsWhatWasStored_EvenOverTheCurrentLimit()
    {
        var id = Guid.CreateVersion7();
        var folderId = Guid.CreateVersion7();
        string stored = new('a', 501);

        var document = Document.Rehydrate(id, _spaceId, folderId, stored, Visibility.GmOnly, 7, [ABlock("[1]"), ABlock("[2]")]);

        document.Id.Value.ShouldBe(id);
        document.FolderId.Value.ShouldBe(folderId);
        document.Title.ShouldBe(stored);
        document.ContentFormat.ShouldBe(7);
        document.Blocks.ShouldBe([ABlock("[1]"), ABlock("[2]")]);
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
            Visibility.GmOnly,
            Document.CurrentContentFormat,
            []));

    [Fact]
    public void ReplaceBlocks_TakesTheNewBlocksInTheirOrder()
    {
        var document = Create("Alpha");
        document.ReplaceBlocks([ABlock("[1]")]);
        List<DocumentBlock> blocks = [ABlock("[3]"), ABlock("[2]")];

        document.ReplaceBlocks(blocks);
        blocks.Clear();

        document.Blocks.ShouldBe([ABlock("[3]"), ABlock("[2]")]);
    }

    [Fact]
    public void ReplaceBlocks_Takes1000Blocks()
    {
        var document = Create("Alpha");

        document.ReplaceBlocks(Blocks(1000));

        document.Blocks.Count.ShouldBe(1000);
    }

    [Fact]
    public void ReplaceBlocks_Refuses1001Blocks_AndKeepsWhatItHeld()
    {
        var document = Create("Alpha");
        document.ReplaceBlocks([ABlock("[1]")]);

        Should.Throw<DomainException>(() => document.ReplaceBlocks(Blocks(1001)));

        document.Blocks.ShouldBe([ABlock("[1]")]);
    }

    [Fact]
    public void ReplaceBlocks_TakesAMebibyteOfContent_CountedInUtf8Bytes()
    {
        var document = Create("Alpha");

        document.ReplaceBlocks([BlockOfBytes(524_288), BlockOfBytes(524_288)]);

        document.Blocks.Count.ShouldBe(2);
    }

    [Fact]
    public void ReplaceBlocks_RefusesOneByteOverAMebibyte_AndKeepsWhatItHeld()
    {
        var document = Create("Alpha");
        document.ReplaceBlocks([ABlock("[1]")]);

        Should.Throw<DomainException>(() => document.ReplaceBlocks([BlockOfBytes(524_288), BlockOfBytes(524_289)]));

        document.Blocks.ShouldBe([ABlock("[1]")]);
    }

    private static DocumentBlock ABlock(string json) => new(BlockType.Text, new BlockContent(json));

    private static DocumentBlock[] Blocks(int count) => [.. Enumerable.Repeat(ABlock("[1]"), count)];

    // Two bytes each in UTF-8: a count of characters would let twice the limit through.
    private static DocumentBlock BlockOfBytes(int bytes) => ABlock(new string('é', bytes / 2) + new string('a', bytes % 2));

    private static Document Create(string title) => Document.Create(_spaceId, _folderId, title);
}
