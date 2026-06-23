using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleDMS.Domain.Entities;

namespace SimpleDMS.Infrastructure.Persistence.Configurations;

public sealed class DocumentVersionConfiguration : AuditableEntityConfiguration<DocumentVersion>
{
    protected override void ConfigureEntity(EntityTypeBuilder<DocumentVersion> builder)
    {
        builder.ToTable("DocumentVersions");

        builder.Property(v => v.DocumentId)
            .IsRequired();

        builder.Property(v => v.VersionNumber)
            .IsRequired();

        builder.Property(v => v.FileName)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(v => v.FileSize)
            .IsRequired();

        builder.Property(v => v.FilePath)
            .IsRequired()
            .HasMaxLength(1000);

        builder.HasIndex(v => new { v.DocumentId, v.VersionNumber })
            .IsUnique();
    }
}
