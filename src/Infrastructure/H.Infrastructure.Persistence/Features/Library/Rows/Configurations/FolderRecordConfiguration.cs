using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Configurations;

internal sealed class FolderRecordConfiguration : IEntityTypeConfiguration<FolderRecord>
{
    internal const string Schema = "library";

    public void Configure(EntityTypeBuilder<FolderRecord> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Folders", Schema);

        builder.HasKey(record => record.Id);

        builder.Property(record => record.Id).ValueGeneratedNever();

        builder.Property(record => record.SpaceId).IsRequired();

        builder.HasIndex(record => new { record.SpaceId, record.Origin })
            .IsUnique()
            .HasDatabaseName("IX_Folders_SpaceId_Origin");

        builder.Property(record => record.Name)
            .HasMaxLength(Folder.NameMaxLength)
            .IsRequired();

        builder.Property(record => record.Origin)
            .HasConversion(new ValueConverter<FolderOrigin, string>(
                origin => FolderOriginNames.Of(origin),
                name => FolderOriginNames.Parse(name)))
            .HasMaxLength(FolderOriginNames.MaxLength);

        builder.Property(record => record.Order);

        builder.Property(record => record.CreatedAt).IsRequired();
        builder.Property(record => record.CreatedBy);
        builder.Property(record => record.LastModifiedAt);
        builder.Property(record => record.LastModifiedBy);

        builder.Property(record => record.Version).IsVersion();
    }
}
