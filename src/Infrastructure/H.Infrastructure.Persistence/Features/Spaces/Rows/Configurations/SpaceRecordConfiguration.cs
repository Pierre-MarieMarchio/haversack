using Haversack.Domain.Features.Spaces.Model.Entities;
using Haversack.Domain.Features.Spaces.Model.ValueObjects;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Haversack.Infrastructure.Persistence.Features.Spaces.Rows.Configurations;

internal sealed class SpaceRecordConfiguration : IEntityTypeConfiguration<SpaceRecord>
{
    internal const string Schema = "spaces";

    public void Configure(EntityTypeBuilder<SpaceRecord> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Spaces", Schema);

        builder.HasKey(record => record.Id);

        builder.Property(record => record.Id).ValueGeneratedNever();

        builder.Property(record => record.OwnerId).IsRequired();

        builder.HasIndex(record => new { record.OwnerId, record.LastChangedAt, record.Id })
            .HasDatabaseName("IX_Spaces_OwnerId_LastChangedAt_Id");

        builder.Property(record => record.Name)
            .HasMaxLength(Space.NameMaxLength)
            .IsRequired();

        builder.Property(record => record.Description)
            .HasMaxLength(Space.DescriptionMaxLength);

        builder.Property(record => record.GameSystem)
            .HasMaxLength(Space.GameSystemMaxLength);

        builder.Property(record => record.Type)
            .HasConversion(type => SpaceTypeNames.Of(type), name => SpaceTypeNames.Parse(name))
            .HasMaxLength(SpaceTypeNames.MaxLength)
            .IsRequired();

        builder.Property(record => record.CreatedAt).IsRequired();
        builder.Property(record => record.CreatedBy);
        builder.Property(record => record.LastModifiedAt);
        builder.Property(record => record.LastModifiedBy);

        builder.Property(record => record.LastChangedAt)
            .IsStoredFirstNonNullOf(nameof(SpaceRecord.LastModifiedAt), nameof(SpaceRecord.CreatedAt));

        builder.Property(record => record.Version).IsVersion();
    }
}
