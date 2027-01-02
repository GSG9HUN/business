using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playback.Persistence.Database.Configurations;

/// <summary>Binds PlaybackStreamVersionEntity to the existing playback_stream_versions schema.</summary>
internal sealed class PlaybackStreamVersionConfiguration : IEntityTypeConfiguration<PlaybackStreamVersionEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlaybackStreamVersionEntity> builder)
    {
        builder.ToTable("playback_stream_versions", "public");
        builder.HasKey(row => new { row.GuildId, row.Stream });

        builder.Property(row => row.GuildId)
            .HasColumnName("guild_id")
            .HasColumnType("numeric(20,0)");

        builder.Property(row => row.Stream)
            .HasColumnName("stream");

        builder.Property(row => row.Version)
            .HasColumnName("version");
    }
}
