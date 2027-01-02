using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Database;

/// <summary>Exposes public.identity_schema_migrations as a read-only source.</summary>
internal sealed class SchemaMigrationConfiguration : IEntityTypeConfiguration<SchemaMigration>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SchemaMigration> builder)
    {
        builder.HasNoKey();
        builder.ToView("identity_schema_migrations", "public");
        builder.Property(row => row.Version)
            .HasColumnName("version");
    }
}
