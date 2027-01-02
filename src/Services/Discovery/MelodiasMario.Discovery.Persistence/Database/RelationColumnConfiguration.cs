using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Exposes pg_catalog.pg_attribute as a read-only source.</summary>
internal sealed class RelationColumnConfiguration : IEntityTypeConfiguration<RelationColumn>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RelationColumn> builder)
    {
        builder.HasNoKey();
        builder.ToView("pg_attribute", "pg_catalog");
        builder.Property(row => row.TableId)
            .HasColumnName("attrelid");
        builder.Property(row => row.Number)
            .HasColumnName("attnum");
        builder.Property(row => row.Name)
            .HasColumnName("attname");
        builder.Property(row => row.Dropped)
            .HasColumnName("attisdropped");
    }
}
