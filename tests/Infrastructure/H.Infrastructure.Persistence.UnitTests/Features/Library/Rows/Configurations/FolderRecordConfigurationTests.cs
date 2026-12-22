using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Configurations;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Persistence.UnitTests.Features.Library.Rows.Configurations;

public sealed class FolderRecordConfigurationTests
{
    [Fact]
    public void TheVersion_IsTheDatabasesOwnConcurrencyToken()
    {
        var version = Entity().FindProperty(nameof(FolderRecord.Version))!;

        version.IsConcurrencyToken.ShouldBeTrue();
        version.GetColumnName().ShouldBe(DatabaseProvider.VersionColumnName);
    }

    [Theory]
    [InlineData(nameof(FolderRecord.Name), Folder.NameMaxLength)]
    [InlineData(nameof(FolderRecord.Origin), FolderOriginNames.MaxLength)]
    public void EveryTextColumn_IsAsLongAsTheDomainAllows(string property, int expected) =>
        Entity().FindProperty(property)!.GetMaxLength().ShouldBe(expected);

    [Fact]
    public void OnlyTheOriginAndTheOrder_MayBeLeftEmpty()
    {
        Entity().FindProperty(nameof(FolderRecord.SpaceId))!.IsNullable.ShouldBeFalse();
        Entity().FindProperty(nameof(FolderRecord.Name))!.IsNullable.ShouldBeFalse();
        Entity().FindProperty(nameof(FolderRecord.Origin))!.IsNullable.ShouldBeTrue();
        Entity().FindProperty(nameof(FolderRecord.Order))!.IsNullable.ShouldBeTrue();
    }

    [Fact]
    public void ASpace_HoldsOneFolderOfEachOrigin()
    {
        var index = Entity().GetIndexes().ShouldHaveSingleItem();

        index.IsUnique.ShouldBeTrue();
        index.Properties.Select(property => property.Name)
            .ShouldBe([nameof(FolderRecord.SpaceId), nameof(FolderRecord.Origin)]);
    }

    [Fact]
    public void TheOriginColumn_HoldsTheNameOfTheOrigin()
    {
        var converter = Entity().FindProperty(nameof(FolderRecord.Origin))!.GetTypeMapping().Converter;

        converter.ShouldNotBeNull();
        converter.ConvertToProvider(FolderOrigin.Unsorted).ShouldBe("UNSORTED");
        converter.ConvertFromProvider("UNSORTED").ShouldBe(FolderOrigin.Unsorted);
    }

    [Fact]
    public void TheTable_LivesInItsOwnSchema()
    {
        Entity().GetTableName().ShouldBe("Folders");
        Entity().GetSchema().ShouldBe(FolderRecordConfiguration.Schema);
    }

    private static IEntityType Entity()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseDatabase(DatabaseProvider.DesignTimeConnectionString)
            .Options);

        return context.Model.FindEntityType(typeof(FolderRecord))!;
    }
}
