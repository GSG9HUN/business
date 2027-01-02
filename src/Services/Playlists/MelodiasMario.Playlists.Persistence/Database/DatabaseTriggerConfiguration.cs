using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Exposes pg_catalog.pg_trigger as a read-only source.</summary>
internal sealed class DatabaseTriggerConfiguration : IEntityTypeConfiguration<DatabaseTrigger>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<DatabaseTrigger> builder)
    {
        builder.HasNoKey();
        builder.ToView("pg_trigger", "pg_catalog");
        builder.Property(row => row.TableId)
            .HasColumnName("tgrelid");
        builder.Property(row => row.Name)
            .HasColumnName("tgname");
        builder.Property(row => row.Mode)
            .HasColumnName("tgenabled");
    }
}
