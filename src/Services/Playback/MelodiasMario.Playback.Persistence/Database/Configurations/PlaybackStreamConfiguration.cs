using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playback.Persistence.Database.Configurations;

/// <summary>Binds PlaybackStreamEntity to the existing playback_streams schema.</summary>
internal sealed class PlaybackStreamConfiguration : IEntityTypeConfiguration<PlaybackStreamEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlaybackStreamEntity> builder)
    {
        builder.ToTable("playback_streams", "public");
        builder.HasKey(row => row.GuildId);

        builder.Property(row => row.GuildId)
            .HasColumnName("guild_id")
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(row => row.Version)
            .HasColumnName("version");
    }
}
