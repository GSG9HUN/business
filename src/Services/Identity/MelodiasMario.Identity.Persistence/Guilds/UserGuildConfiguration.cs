using MelodiasMario.Identity.Persistence.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Guilds;

internal sealed class UserGuildConfiguration : IEntityTypeConfiguration<UserGuildEntity>
{
    public void Configure(EntityTypeBuilder<UserGuildEntity> builder)
    {
        builder.ToTable("user_guilds");

        builder.HasKey(entity => new { entity.DiscordUserId, entity.GuildId });

        builder.Property(entity => entity.DiscordUserId)
            .HasColumnName("discord_user_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(entity => entity.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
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
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .IsRequired();

        builder.Property(entity => entity.IsOwner)
            .HasColumnName("is_owner")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(entity => entity.LastSeenAtUtc)
            .HasColumnName("last_seen_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasIndex(entity => entity.GuildId);

        builder.HasOne<MobileAppUserEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.DiscordUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<GuildDataEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
