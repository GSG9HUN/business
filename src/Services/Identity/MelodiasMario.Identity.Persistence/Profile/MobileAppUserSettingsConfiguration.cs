using MelodiasMario.Identity.Persistence.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Profile;

/// <summary>Maps the profile defaults used when a user first signs in.</summary>
internal sealed class MobileAppUserSettingsConfiguration : IEntityTypeConfiguration<MobileAppUserSettingsEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MobileAppUserSettingsEntity> builder)
    {
        builder.ToTable("mobile_app_user_settings", table =>
        {
            table.HasCheckConstraint("ck_mobile_app_user_settings_theme", "theme IN ('dark', 'light', 'system')");
        });

        builder.HasKey(entity => entity.DiscordUserId);

        builder.Property(entity => entity.DiscordUserId)
            .HasColumnName("discord_user_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(entity => entity.LanguageCode)
            .HasColumnName("language_code")
            .HasMaxLength(10)
            .HasSentinel(string.Empty)
            .HasDefaultValue("en")
            .IsRequired();

        builder.Property(entity => entity.Theme)
            .HasColumnName("theme")
            .HasMaxLength(20)
            .HasSentinel(string.Empty)
            .HasDefaultValue("system")
            .IsRequired();

        builder.Property(entity => entity.HapticFeedbackEnabled)
            .HasColumnName("haptic_feedback_enabled")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(entity => entity.SoundEffectsEnabled)
            .HasColumnName("sound_effects_enabled")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(entity => entity.TelemetryEnabled)
            .HasColumnName("telemetry_enabled")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(entity => entity.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne<MobileAppUserEntity>()
            .WithOne()
            .HasForeignKey<MobileAppUserSettingsEntity>(entity => entity.DiscordUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
