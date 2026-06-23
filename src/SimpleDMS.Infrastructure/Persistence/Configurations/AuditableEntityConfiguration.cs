using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SimpleDMS.Domain.Common;

namespace SimpleDMS.Infrastructure.Persistence.Configurations;

public abstract class AuditableEntityConfiguration<T> : IEntityTypeConfiguration<T>
    where T : BaseEntity
{
    public void Configure(EntityTypeBuilder<T> builder)
    {
        ConfigureEntity(builder);

        builder.Property(entity => entity.CreatedAt)
            .IsRequired();

        builder.Property(entity => entity.UpdatedAt);

        builder.Property(entity => entity.CreatedBy);

        builder.Property(entity => entity.UpdatedBy);

        builder.Property(entity => entity.IsDeleted)
            .IsRequired();

        builder.Property(entity => entity.DeletedAt);
    }

    protected abstract void ConfigureEntity(EntityTypeBuilder<T> builder);
}
