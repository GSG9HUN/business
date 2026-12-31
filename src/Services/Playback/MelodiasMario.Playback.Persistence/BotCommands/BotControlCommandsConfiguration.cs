using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playback.Persistence.BotCommands;

/// <summary>
/// Configures PostgreSQL storage, keys, and relationships for bot control commands.
/// </summary>
public class BotControlCommandsConfiguration : IEntityTypeConfiguration<BotControlCommandEntity>
{

    /// <inheritdoc/>
    public void Configure(EntityTypeBuilder<BotControlCommandEntity> builder)
    {
        builder.ToTable("bot_control_commands");
        builder.HasKey(entity => entity.CommandId);
        builder.Property(entity => entity.CommandId)
            .HasColumnName("command_id")
            .IsRequired();

        builder.Property(entity => entity.OriginOperationId)
            .HasColumnName("origin_operation_id");

        builder.Property(entity => entity.Type)
            .HasColumnName("type")
            .IsRequired();
        builder.Property(entity => entity.PayloadJson)
            .HasColumnName("payload_json");
        builder.Property(entity => entity.PlaylistSavedCount)
            .HasColumnName("playlist_saved_count");
        builder.Property(entity => entity.Status)
            .HasColumnName("status")
            .IsRequired();
        builder.Property(entity => entity.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .IsRequired();
        builder.Property(entity => entity.UserId)
            .HasColumnName("user_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .IsRequired();
        builder.Property(entity => entity.ErrorMessage)
            .HasColumnName("error_message");
        builder.Property(entity => entity.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();
        builder.Property(entity => entity.ClaimedAtUtc)
            .HasColumnName("claimed_at_utc");
        builder.Property(entity => entity.CompletedAtUtc)
            .HasColumnName("completed_at_utc");
        builder.Property(command => command.ResultJson)
            .HasColumnName("result_json");
        builder.HasIndex(entity => entity.Status);
    }
}
