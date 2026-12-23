using Haversack.Domain.Features.Library.Model.ValueObjects;
using Haversack.Infrastructure.Core.Common.Contexts;
using Haversack.Infrastructure.Persistence.Features.Library.Rows.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Haversack.Infrastructure.Persistence.Features.Library.Rows.Configurations;

internal sealed class DocumentBlockRecordConfiguration : IEntityTypeConfiguration<DocumentBlockRecord>
{
    public void Configure(EntityTypeBuilder<DocumentBlockRecord> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("DocumentBlocks", FolderRecordConfiguration.Schema);

        builder.HasKey(block => new { block.DocumentId, block.Order });

        builder.Property(block => block.Type)
            .HasConversion(type => BlockTypeNames.Of(type), name => BlockTypeNames.Parse(name))
            .HasMaxLength(BlockTypeNames.MaxLength)
            .IsRequired();

        builder.Property(block => block.Content)
            .IsJson()
            .IsRequired();
    }
}
