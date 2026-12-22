using Haversack.Domain.Core.Common.Abstractions;
using Haversack.Domain.Core.Common.Primitives;
using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Mapping;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Persistence.UnitTests.Features.Spaces;

public sealed class SpaceMapperFidelityTests
{
    [Fact]
    public void EveryPieceOfState_SurvivesTheRoundTrip()
    {
        var createdAt = new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);
        var modifiedAt = new DateTimeOffset(2026, 3, 5, 8, 9, 10, TimeSpan.Zero);
        var createdBy = new Guid("11111111-2222-3333-4444-555555555555");
        var modifiedBy = new Guid("66666666-7777-8888-9999-aaaaaaaaaaaa");
        var ownerId = UserId.Create(new Guid("4b7f1d92-4c8a-4f4b-9a1e-0d2f3c4b5a60"));

        var original = Space.Rehydrate(
            new Guid("0199a3c4-1111-7000-8000-000000000001"),
            ownerId,
            SpaceType.OneShot,
            new SpaceContent(
                "Alpha",
                "Some text",
                "Alpha"));

        ((IVersioned)original).SetVersion(987_654u);
        ((IAuditable)original).SetCreated(createdAt, createdBy);
        ((IAuditable)original).SetLastModified(modifiedAt, modifiedBy);

        var mapper = new SpaceMapper();

        var roundTripped = mapper.ToAggregate(mapper.ToNewRecord(original));

        roundTripped.Id.ShouldBe(original.Id);
        roundTripped.OwnerId.ShouldBe(ownerId);
        roundTripped.Name.ShouldBe("Alpha");
        roundTripped.Description.ShouldBe("Some text");
        roundTripped.GameSystem.ShouldBe("Alpha");
        roundTripped.Type.ShouldBe(SpaceType.OneShot);
        roundTripped.Version.ShouldBe(987_654u);
        roundTripped.CreatedAt.ShouldBe(createdAt);
        roundTripped.CreatedBy.ShouldBe(createdBy);
        roundTripped.LastModifiedAt.ShouldBe(modifiedAt);
        roundTripped.LastModifiedBy.ShouldBe(modifiedBy);
    }
}
