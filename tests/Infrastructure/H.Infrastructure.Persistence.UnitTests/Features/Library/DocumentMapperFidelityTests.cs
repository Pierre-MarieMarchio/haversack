using Haversack.Domain.Core.Common.Abstractions;
using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Mapping;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Persistence.UnitTests.Features.Library;

public sealed class DocumentMapperFidelityTests
{
    [Fact]
    public void EveryPieceOfState_SurvivesTheRoundTrip()
    {
        var createdAt = new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);
        var modifiedAt = new DateTimeOffset(2026, 3, 5, 8, 9, 10, TimeSpan.Zero);
        var createdBy = new Guid("11111111-2222-3333-4444-555555555555");
        var modifiedBy = new Guid("66666666-7777-8888-9999-aaaaaaaaaaaa");
        var spaceId = new Guid("4b7f1d92-4c8a-4f4b-9a1e-0d2f3c4b5a60");
        var folderId = new Guid("0199a3c4-2222-7000-8000-000000000002");

        var original = Document.Rehydrate(
            new Guid("0199a3c4-1111-7000-8000-000000000001"),
            spaceId,
            folderId,
            "Alpha",
            Visibility.GmOnly,
            7,
            [ABlock("[1]"), ABlock("[2]")]);

        ((IVersioned)original).SetVersion(987_654u);
        ((IAuditable)original).SetCreated(createdAt, createdBy);
        ((IAuditable)original).SetLastModified(modifiedAt, modifiedBy);

        var mapper = new DocumentMapper();

        var roundTripped = mapper.ToAggregate(mapper.ToNewRecord(original));

        roundTripped.Id.ShouldBe(original.Id);
        roundTripped.SpaceId.ShouldBe(spaceId);
        roundTripped.FolderId.Value.ShouldBe(folderId);
        roundTripped.Title.ShouldBe("Alpha");
        roundTripped.Visibility.ShouldBe(Visibility.GmOnly);
        roundTripped.ContentFormat.ShouldBe(7);
        roundTripped.Blocks.ShouldBe([ABlock("[1]"), ABlock("[2]")]);
        roundTripped.Version.ShouldBe(987_654u);
        roundTripped.CreatedAt.ShouldBe(createdAt);
        roundTripped.CreatedBy.ShouldBe(createdBy);
        roundTripped.LastModifiedAt.ShouldBe(modifiedAt);
        roundTripped.LastModifiedBy.ShouldBe(modifiedBy);
    }

    [Fact]
    public void WriteTo_PutsTheFolderTheTitleAndTheVisibilityOnAStoredRow()
    {
        var folderId = new Guid("0199a3c4-2222-7000-8000-000000000002");
        var stored = new DocumentRecord
        {
            FolderId = new Guid("0199a3c4-3333-7000-8000-000000000003"),
            Title = "Beta",
            // GmOnly is the only visibility and the default of the enum: a stored GmOnly would hide a lost write.
            Visibility = (Visibility)(-1),
        };
        var aggregate = Document.Rehydrate(
            new Guid("0199a3c4-1111-7000-8000-000000000001"),
            new Guid("4b7f1d92-4c8a-4f4b-9a1e-0d2f3c4b5a60"),
            folderId,
            "Alpha",
            Visibility.GmOnly,
            7,
            []);

        new DocumentMapper().WriteTo(aggregate, stored);

        stored.FolderId.ShouldBe(folderId);
        stored.Title.ShouldBe("Alpha");
        stored.Visibility.ShouldBe(Visibility.GmOnly);
        stored.ContentFormat.ShouldBe(7);
    }

    [Fact]
    public void ToNewRecord_GivesEachBlockARowAtItsPlace()
    {
        var record = new DocumentMapper().ToNewRecord(ADocumentHolding("[1]", "[2]"));

        record.Blocks.Select(block => (block.DocumentId, block.Order, block.Type, block.Content)).ShouldBe(
        [
            (record.Id, 0, BlockType.Text, "[1]"),
            (record.Id, 1, BlockType.Text, "[2]"),
        ]);
    }

    [Fact]
    public void ToAggregate_ReadsTheBlocksInTheOrderOfTheirPlaces_HoweverTheRowsComeBack()
    {
        var record = AStoredRow();
        record.Blocks.Add(ARow(record.Id, 1, "[2]"));
        record.Blocks.Add(ARow(record.Id, 0, "[1]"));

        new DocumentMapper().ToAggregate(record).Blocks.ShouldBe([ABlock("[1]"), ABlock("[2]")]);
    }

    [Fact]
    public void WriteTo_RewritesTheRowOfAPlaceThatStays_AndAddsTheRowOfANewOne()
    {
        var record = AStoredRow();
        var first = ARow(record.Id, 0, "[1]");
        record.Blocks.Add(first);

        new DocumentMapper().WriteTo(ADocumentHolding("[3]", "[4]"), record);

        record.Blocks.Count.ShouldBe(2);
        record.Blocks.First().ShouldBeSameAs(first);
        first.Content.ShouldBe("[3]");
        record.Blocks.Last().Order.ShouldBe(1);
        record.Blocks.Last().Content.ShouldBe("[4]");
    }

    [Fact]
    public void WriteTo_RemovesTheRowsBeyondTheLastBlock()
    {
        var record = AStoredRow();
        record.Blocks.Add(ARow(record.Id, 0, "[1]"));
        record.Blocks.Add(ARow(record.Id, 1, "[2]"));

        new DocumentMapper().WriteTo(ADocumentHolding("[1]"), record);

        record.Blocks.ShouldHaveSingleItem().Order.ShouldBe(0);
    }

    private static DocumentBlock ABlock(string json) => new(BlockType.Text, new BlockContent(json));

    private static DocumentBlockRecord ARow(Guid documentId, int order, string json) =>
        new() { DocumentId = documentId, Order = order, Type = BlockType.Text, Content = json };

    private static DocumentRecord AStoredRow() => new()
    {
        Id = new Guid("0199a3c4-1111-7000-8000-000000000001"),
        FolderId = new Guid("0199a3c4-2222-7000-8000-000000000002"),
        Title = "Alpha",
    };

    private static Document ADocumentHolding(params string[] contents) =>
        Document.Rehydrate(
            new Guid("0199a3c4-1111-7000-8000-000000000001"),
            new Guid("4b7f1d92-4c8a-4f4b-9a1e-0d2f3c4b5a60"),
            new Guid("0199a3c4-2222-7000-8000-000000000002"),
            "Alpha",
            Visibility.GmOnly,
            Document.CurrentContentFormat,
            contents.Select(ABlock));
}
