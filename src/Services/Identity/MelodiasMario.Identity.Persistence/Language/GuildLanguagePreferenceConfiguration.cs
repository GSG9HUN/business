using MelodiasMario.Identity.Persistence.Guilds;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Language;

internal sealed class GuildLanguagePreferenceConfiguration : IEntityTypeConfiguration<GuildLanguagePreferenceEntity>
{
    public void Configure(EntityTypeBuilder<GuildLanguagePreferenceEntity> builder)
    {
        builder.ToTable("guild_language_preferences", table =>
        {
            table.HasCheckConstraint("ck_guild_language_preferences_language", "language_code IN ('en', 'hu')");
        });

        builder.HasKey(entity => entity.GuildId);

        builder.Property(entity => entity.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(entity => entity.LanguageCode)
            .HasColumnName("language_code")
            .HasMaxLength(10)
            .HasDefaultValue("en")
            .IsRequired();

        builder.Property(entity => entity.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();

        builder.HasOne<GuildDataEntity>()
            .WithOne()
            .HasForeignKey<GuildLanguagePreferenceEntity>(entity => entity.GuildId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
