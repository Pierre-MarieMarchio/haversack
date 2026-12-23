using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Configurations;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Shouldly;
using Xunit;

namespace Haversack.Infrastructure.Persistence.UnitTests.Features.Library.Rows.Configurations;

public sealed class DocumentRecordConfigurationTests
{
    [Fact]
    public void TheVersion_IsTheDatabasesOwnConcurrencyToken()
    {
        var version = Entity().FindProperty(nameof(DocumentRecord.Version))!;

        version.IsConcurrencyToken.ShouldBeTrue();
        version.GetColumnName().ShouldBe(DatabaseProvider.VersionColumnName);
    }

    [Theory]
    [InlineData(nameof(DocumentRecord.Title), Document.TitleMaxLength)]
    [InlineData(nameof(DocumentRecord.Visibility), VisibilityNames.MaxLength)]
    public void EveryTextColumn_IsAsLongAsTheDomainAllows(string property, int expected) =>
        Entity().FindProperty(property)!.GetMaxLength().ShouldBe(expected);

    [Fact]
    public void EveryFieldOfADocument_IsRequired()
    {
        Entity().FindProperty(nameof(DocumentRecord.SpaceId))!.IsNullable.ShouldBeFalse();
        Entity().FindProperty(nameof(DocumentRecord.FolderId))!.IsNullable.ShouldBeFalse();
        Entity().FindProperty(nameof(DocumentRecord.Title))!.IsNullable.ShouldBeFalse();
        Entity().FindProperty(nameof(DocumentRecord.Visibility))!.IsNullable.ShouldBeFalse();
        Entity().FindProperty(nameof(DocumentRecord.ContentFormat))!.IsNullable.ShouldBeFalse();
    }

    [Fact]
    public void TheVisibilityColumn_HoldsTheNameOfTheVisibility()
    {
        var converter = Entity().FindProperty(nameof(DocumentRecord.Visibility))!.GetTypeMapping().Converter;

        converter.ShouldNotBeNull();
        converter.ConvertToProvider(Visibility.GmOnly).ShouldBe("GM_ONLY");
        converter.ConvertFromProvider("GM_ONLY").ShouldBe(Visibility.GmOnly);
    }

    [Fact]
    public void AFolder_CannotBeDeletedFromUnderItsDocuments()
    {
        var foreignKey = Entity().GetForeignKeys().ShouldHaveSingleItem();

        foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(FolderRecord));
        foreignKey.Properties.Select(property => property.Name).ShouldBe([nameof(DocumentRecord.FolderId)]);
        foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Restrict);
    }

    [Fact]
    public void AFolder_IsServedByAnIndexOverSpaceFolderLastChangeAndId() =>
        Entity().GetIndexes()
            .Select(index => index.Properties.Select(property => property.Name).ToArray())
            .ShouldContain(columns => columns.SequenceEqual(new[]
            {
                nameof(DocumentRecord.SpaceId),
                nameof(DocumentRecord.FolderId),
                nameof(DocumentRecord.LastChangedAt),
                nameof(DocumentRecord.Id),
            }));

    [Fact]
    public void TwoDocuments_MayShareOneTitle() =>
        Entity().GetIndexes().ShouldNotContain(index => index.IsUnique);

    [Fact]
    public void TheLastChange_IsComputedAndStoredByTheDatabase()
    {
        var lastChange = Entity().FindProperty(nameof(DocumentRecord.LastChangedAt));

        lastChange.ShouldNotBeNull();
        lastChange.GetComputedColumnSql().ShouldBe("COALESCE(\"LastModifiedAt\", \"CreatedAt\")");
        lastChange.GetIsStored().ShouldBe(true);
    }

    [Fact]
    public void TheTable_LivesInTheSchemaOfTheLibrary()
    {
        Entity().GetTableName().ShouldBe("Documents");
        Entity().GetSchema().ShouldBe(FolderRecordConfiguration.Schema);
    }

    private static IEntityType Entity()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseDatabase(DatabaseProvider.DesignTimeConnectionString)
            .Options);

        return context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(DocumentRecord))!;
    }
}
