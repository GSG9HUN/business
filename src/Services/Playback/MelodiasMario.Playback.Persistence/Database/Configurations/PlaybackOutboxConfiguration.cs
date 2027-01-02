using MelodiasMario.Playback.Persistence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playback.Persistence.Database.Configurations;

/// <summary>Binds PlaybackOutboxEntity to the existing playback_outbox schema.</summary>
internal sealed class PlaybackOutboxConfiguration : IEntityTypeConfiguration<PlaybackOutboxEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlaybackOutboxEntity> builder)
    {
        builder.ToTable("playback_outbox", "public");
        builder.HasKey(row => new { row.GuildId, row.Version });

        builder.HasIndex(row => row.EventId)
            .IsUnique();
        builder.HasOne<PlaybackStreamEntity>()
            .WithMany()
            .HasForeignKey(row => row.GuildId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(row => row.GuildId)
            .HasColumnName("guild_id")
            .HasColumnType("numeric(20,0)");

        builder.Property(row => row.Version)
            .HasColumnName("version");

        builder.Property(row => row.EventId)
            .HasColumnName("event_id");

        builder.Property(row => row.Channel)
            .HasColumnName("channel");

        builder.Property(row => row.EventName)
            .HasColumnName("event_name");

        builder.Property(row => row.CommandJson)
            .HasColumnName("command_json");

        builder.Property(row => row.PayloadJson)
            .HasColumnName("payload_json")
            .HasColumnType("jsonb");

        builder.Property(row => row.StreamVersion)
            .HasColumnName("stream_version");

        builder.Property(row => row.OriginOperationId)
            .HasColumnName("origin_operation_id");
    }
}
