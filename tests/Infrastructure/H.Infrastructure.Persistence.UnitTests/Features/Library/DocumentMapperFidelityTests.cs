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
            Visibility.GmOnly);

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
            Visibility.GmOnly);

        new DocumentMapper().WriteTo(aggregate, stored);

        stored.FolderId.ShouldBe(folderId);
        stored.Title.ShouldBe("Alpha");
        stored.Visibility.ShouldBe(Visibility.GmOnly);
    }
}
