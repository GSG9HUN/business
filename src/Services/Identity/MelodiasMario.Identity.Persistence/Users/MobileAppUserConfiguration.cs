using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Users;

internal sealed class MobileAppUserConfiguration : IEntityTypeConfiguration<MobileAppUserEntity>
{
    public void Configure(EntityTypeBuilder<MobileAppUserEntity> builder)
    {
        builder.ToTable("mobile_app_users");

        builder.HasKey(entity => entity.DiscordUserId);

        builder.Property(entity => entity.DiscordUserId)
            .HasColumnName("discord_user_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(entity => entity.Username)
            .HasColumnName("username")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(entity => entity.GlobalName)
            .HasColumnName("global_name")
            .HasMaxLength(100);

        builder.Property(entity => entity.AvatarHash)
            .HasColumnName("avatar_hash")
            .HasMaxLength(100);

        builder.Property(entity => entity.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(entity => entity.LastLoginAtUtc)
            .HasColumnName("last_login_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();
    }
}
