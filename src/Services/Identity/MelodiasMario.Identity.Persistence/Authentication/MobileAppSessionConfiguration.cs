using MelodiasMario.Identity.Persistence.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Authentication;

internal sealed class MobileAppSessionConfiguration : IEntityTypeConfiguration<MobileAppSessionEntity>
{
    public void Configure(EntityTypeBuilder<MobileAppSessionEntity> builder)
    {
        builder.ToTable("mobile_app_sessions");

        builder.HasKey(entity => entity.SessionId);

        builder.Property(entity => entity.SessionId)
            .HasColumnName("session_id")
            .ValueGeneratedNever();

        builder.Property(entity => entity.DiscordUserId)
            .HasColumnName("discord_user_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .IsRequired();

        builder.Property(entity => entity.RefreshTokenHash)
            .HasColumnName("refresh_token_hash")
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(entity => entity.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(entity => entity.LastRefreshedAtUtc)
            .HasColumnName("last_refreshed_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.Property(entity => entity.RefreshTokenExpiresAtUtc)
            .HasColumnName("refresh_token_expires_at_utc")
            .IsRequired();

        builder.Property(entity => entity.RevokedAtUtc)
            .HasColumnName("revoked_at_utc");

        builder.HasIndex(entity => entity.DiscordUserId);

        builder.HasIndex(entity => entity.RefreshTokenHash)
            .IsUnique();

        builder.HasOne<MobileAppUserEntity>()
            .WithMany()
            .HasForeignKey(entity => entity.DiscordUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
