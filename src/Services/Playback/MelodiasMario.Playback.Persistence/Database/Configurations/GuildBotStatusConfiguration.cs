using DC_bot.Configurations.Shared;
using DC_bot.Entities.GuildBotStatus;
using DC_bot.Entities.Guilds;
using Microsoft.EntityFrameworkCore;

namespace DC_bot.Configurations.GuildBotStatus;

/// <summary>
/// Configures PostgreSQL storage, keys, and relationships for guild bot status.
/// </summary>
public class GuildBotStatusConfiguration<TGuild> : IEntityTypeConfiguration<GuildBotStatusEntity>
    where TGuild : PlaybackGuild
{

    /// <inheritdoc/>
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<GuildBotStatusEntity> builder)
    {
        builder.ToTable("guild_bot_status");
        builder.HasKey(entity => entity.GuildId);
        builder.Property(entity => entity.GuildId)
            .HasColumnName("guild_id")
            .HasGuildIdStorage()
            .ValueGeneratedNever();
        builder.Property(entity => entity.ConnectedVoiceChannelName)
            .HasColumnName("connected_voice_channel_name")
            .HasMaxLength(255)
            .ValueGeneratedNever();
        builder.Property(entity => entity.ConnectedVoiceUserCount)
            .HasColumnName("connected_voice_user_count")
            .IsRequired()
            .HasDefaultValue(0)
            .ValueGeneratedNever();
        builder.Property(entity => entity.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .IsRequired()
            .HasDefaultValueSql("now()")
            .ValueGeneratedNever();
        builder.HasOne<TGuild>(nameof(GuildBotStatusEntity.Guild))
            .WithOne(guild => guild.BotStatus)
            .HasForeignKey<GuildBotStatusEntity>(entity => entity.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
