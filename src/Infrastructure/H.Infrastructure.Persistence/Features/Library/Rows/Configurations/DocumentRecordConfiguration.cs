using Haversack.Domain.Features.Library.Model.Entities;
using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Configurations;

internal sealed class DocumentRecordConfiguration : IEntityTypeConfiguration<DocumentRecord>
{
    public void Configure(EntityTypeBuilder<DocumentRecord> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Documents", FolderRecordConfiguration.Schema);

        builder.HasKey(record => record.Id);

        builder.Property(record => record.Id).ValueGeneratedNever();

        builder.Property(record => record.SpaceId).IsRequired();

        builder.HasOne<FolderRecord>()
            .WithMany()
            .HasForeignKey(record => record.FolderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(record => new { record.SpaceId, record.FolderId, record.LastChangedAt, record.Id })
            .HasDatabaseName("IX_Documents_SpaceId_FolderId_LastChangedAt_Id");

        builder.Property(record => record.Title)
            .HasMaxLength(Document.TitleMaxLength)
            .IsRequired();

        builder.Property(record => record.SearchTitle)
            .IsStoredResultOf("library.simplify_title", nameof(DocumentRecord.Title))
            .IsRequired();

        builder.Property(record => record.Visibility)
            .HasConversion(visibility => VisibilityNames.Of(visibility), name => VisibilityNames.Parse(name))
            .HasMaxLength(VisibilityNames.MaxLength)
            .IsRequired();

        builder.Property(record => record.ContentFormat).IsRequired();

        builder.HasMany(record => record.Blocks)
            .WithOne()
            .HasForeignKey(block => block.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(record => record.CreatedAt).IsRequired();
        builder.Property(record => record.CreatedBy);
        builder.Property(record => record.LastModifiedAt);
        builder.Property(record => record.LastModifiedBy);

        builder.Property(record => record.LastChangedAt)
            .IsStoredFirstNonNullOf(nameof(DocumentRecord.LastModifiedAt), nameof(DocumentRecord.CreatedAt));

        builder.Property(record => record.Version).IsVersion();
    }
}
