using MelodiasMario.Configurations.Shared;
using MelodiasMario.Entities.MobileApps;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Configurations.MobileApps;

/// <summary>
/// Configures PostgreSQL storage, keys, and relationships for user guilds.
/// </summary>
public class UserGuildsConfiguration : IEntityTypeConfiguration<UserGuildEntity>
{

    /// <inheritdoc/>
    public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<UserGuildEntity> builder)
    {
        builder.ToTable("user_guilds");
        builder.HasKey(entity => new { entity.DiscordUserId, entity.GuildId });
        builder.Property(entity => entity.DiscordUserId)
            .HasColumnName("discord_user_id")
            .HasGuildIdStorage()
            .ValueGeneratedNever();
        builder.Property(entity => entity.GuildId)
            .HasColumnName("guild_id")
            .HasGuildIdStorage()
            .ValueGeneratedNever();
        builder.Property(entity => entity.Name)
            .HasColumnName("name")
            .HasMaxLength(100)
            .IsRequired();
        builder.Property(entity => entity.IconHash)
            .HasColumnName("icon_hash")
            .HasMaxLength(100);
        builder.Property(entity => entity.Permissions)
            .HasColumnName("permissions")
            .HasGuildIdStorage()
            .IsRequired();
        builder.Property(entity => entity.IsOwner)
            .HasColumnName("is_owner")
            .IsRequired()
            .HasDefaultValue(false);
        builder.Property(entity => entity.LastSeenAtUtc)
            .HasColumnName("last_seen_at_utc")
            .IsRequired()
            .HasDefaultValueSql("now()");
        builder.HasOne(entity => entity.User)
            .WithMany(user => user.Guilds)
            .HasForeignKey(entity => entity.DiscordUserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(entity => entity.Guild)
            .WithMany(guild => guild.UserGuilds)
            .HasForeignKey(entity => entity.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(entity => entity.GuildId);
    }
}
