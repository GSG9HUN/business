using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Binds PlaylistOutboxEntity to the existing playlist_outbox schema.</summary>
internal sealed class PlaylistOutboxConfiguration : IEntityTypeConfiguration<PlaylistOutboxEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlaylistOutboxEntity> builder)
    {
        builder.ToTable("playlist_outbox", "public");
        builder.HasKey(row => new { row.GuildId, row.Version });

        builder.Property(row => row.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)");

        builder.Property(row => row.Version)
            .HasColumnName("version");

        builder.Property(row => row.PlaylistId)
            .HasColumnName("playlist_id");

        builder.Property(row => row.EventName)
            .HasColumnName("event_name");

        builder.Property(row => row.OriginOperationId)
            .HasColumnName("origin_operation_id");
    }
}
