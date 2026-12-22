using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Configurations;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Persistence.UnitTests.Features.Spaces.Rows.Configurations;

public sealed class SpaceRecordConfigurationTests
{
    [Fact]
    public void TheVersion_IsTheDatabasesOwnConcurrencyToken()
    {
        var version = Entity().FindProperty(nameof(SpaceRecord.Version))!;

        version.IsConcurrencyToken.ShouldBeTrue();
        version.GetColumnName().ShouldBe(DatabaseProvider.VersionColumnName);
    }

    [Theory]
    [InlineData(nameof(SpaceRecord.Name), Space.NameMaxLength)]
    [InlineData(nameof(SpaceRecord.Description), Space.DescriptionMaxLength)]
    [InlineData(nameof(SpaceRecord.GameSystem), Space.GameSystemMaxLength)]
    [InlineData(nameof(SpaceRecord.Type), SpaceTypeNames.MaxLength)]
    public void EveryTextColumn_IsAsLongAsTheValidatorAllows(string property, int expected) =>
        Entity().FindProperty(property)!.GetMaxLength().ShouldBe(expected);

    [Fact]
    public void EveryRequiredField_IsANonNullableColumn()
    {
        Entity().FindProperty(nameof(SpaceRecord.Name))!.IsNullable.ShouldBeFalse();
        Entity().FindProperty(nameof(SpaceRecord.Description))!.IsNullable.ShouldBeTrue();
        Entity().FindProperty(nameof(SpaceRecord.GameSystem))!.IsNullable.ShouldBeTrue();
        Entity().FindProperty(nameof(SpaceRecord.Type))!.IsNullable.ShouldBeFalse();
    }

    [Theory]
    [InlineData(SpaceType.Campaign, "CAMPAIGN")]
    [InlineData(SpaceType.OneShot, "ONE_SHOT")]
    public void TheTypeColumn_HoldsTheNameOfTheType(SpaceType type, string stored)
    {
        var converter = Entity().FindProperty(nameof(SpaceRecord.Type))!.GetTypeMapping().Converter;

        converter.ShouldNotBeNull();
        converter.ConvertToProvider(type).ShouldBe(stored);
        converter.ConvertFromProvider(stored).ShouldBe(type);
    }

    [Fact]
    public void TheTable_LivesInItsOwnSchema()
    {
        Entity().GetTableName().ShouldBe("Spaces");
        Entity().GetSchema().ShouldBe(SpaceRecordConfiguration.Schema);
    }

    [Fact]
    public void TheList_IsServedByAnIndexOverOwnerLastChangeAndId() =>
        Entity().GetIndexes()
            .Select(index => index.Properties.Select(property => property.Name).ToArray())
            .ShouldContain(columns => columns.SequenceEqual(new[]
            {
                nameof(SpaceRecord.OwnerId),
                nameof(SpaceRecord.LastChangedAt),
                nameof(SpaceRecord.Id),
            }));

    [Fact]
    public void NoIndex_CoversTheOwnerAlone() =>
        Entity().GetIndexes().ShouldNotContain(index =>
            index.Properties.Count == 1 && index.Properties[0].Name == nameof(SpaceRecord.OwnerId));

    [Fact]
    public void TheLastChange_IsComputedAndStoredByTheDatabase()
    {
        var lastChange = Entity().FindProperty(nameof(SpaceRecord.LastChangedAt));

        lastChange.ShouldNotBeNull();
        lastChange.GetComputedColumnSql().ShouldBe("COALESCE(\"LastModifiedAt\", \"CreatedAt\")");
        lastChange.GetIsStored().ShouldBe(true);
    }

    private static IEntityType Entity()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseDatabase(DatabaseProvider.DesignTimeConnectionString)
            .Options);

        return context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(SpaceRecord))!;
    }
}
