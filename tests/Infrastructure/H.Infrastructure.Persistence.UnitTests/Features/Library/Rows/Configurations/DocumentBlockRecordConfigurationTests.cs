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

public sealed class DocumentBlockRecordConfigurationTests
{
    [Fact]
    public void ABlock_IsKnownByItsDocumentAndItsPlace_SoThatNoTwoShareOne() =>
        Entity().FindPrimaryKey()!.Properties.Select(property => property.Name)
            .ShouldBe([nameof(DocumentBlockRecord.DocumentId), nameof(DocumentBlockRecord.Order)]);

    [Fact]
    public void TheKey_IsTheOnlyIndex() => Entity().GetIndexes().ShouldBeEmpty();

    [Fact]
    public void TheBlocksOfADocument_AreDeletedWithItByTheDatabase()
    {
        var foreignKey = Entity().GetForeignKeys().ShouldHaveSingleItem();

        foreignKey.PrincipalEntityType.ClrType.ShouldBe(typeof(DocumentRecord));
        foreignKey.Properties.Select(property => property.Name).ShouldBe([nameof(DocumentBlockRecord.DocumentId)]);
        foreignKey.DeleteBehavior.ShouldBe(DeleteBehavior.Cascade);
    }

    [Fact]
    public void TheContentColumn_HoldsJson() =>
        Entity().FindProperty(nameof(DocumentBlockRecord.Content))!.GetColumnType().ShouldBe("jsonb");

    [Fact]
    public void TheTypeColumn_HoldsTheNameOfTheType()
    {
        var type = Entity().FindProperty(nameof(DocumentBlockRecord.Type))!;
        var converter = type.GetTypeMapping().Converter;

        type.GetMaxLength().ShouldBe(BlockTypeNames.MaxLength);
        converter.ShouldNotBeNull();
        converter.ConvertToProvider(BlockType.Text).ShouldBe("TEXT");
        converter.ConvertFromProvider("TEXT").ShouldBe(BlockType.Text);
    }

    [Fact]
    public void EveryFieldOfABlock_IsRequired() =>
        Entity().GetProperties().ShouldAllBe(property => !property.IsNullable);

    [Fact]
    public void TheTable_LivesInTheSchemaOfTheLibrary()
    {
        Entity().GetTableName().ShouldBe("DocumentBlocks");
        Entity().GetSchema().ShouldBe(FolderRecordConfiguration.Schema);
    }

    private static IEntityType Entity()
    {
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseDatabase(DatabaseProvider.DesignTimeConnectionString)
            .Options);

        return context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(DocumentBlockRecord))!;
    }
}
