using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Binds PlaylistEventHeadEntity to the existing playlist_event_heads schema.</summary>
internal sealed class PlaylistEventHeadConfiguration : IEntityTypeConfiguration<PlaylistEventHeadEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlaylistEventHeadEntity> builder)
    {
        builder.ToTable("playlist_event_heads", "public");
        builder.HasKey(row => row.GuildId);

        builder.Property(row => row.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(row => row.Version)
            .HasColumnName("version");
    }
}
