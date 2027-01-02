using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Maps Identity guild entitlements and membership state.</summary>
internal sealed class GuildDataConfiguration : IEntityTypeConfiguration<GuildDataEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GuildDataEntity> builder)
    {
        builder.ToTable("guild_data");

        builder.HasKey(entity => entity.GuildId);

        builder.Property(entity => entity.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(entity => entity.BotPresent)
            .HasColumnName("bot_present")
            .HasDefaultValue(true);

        builder.Property(entity => entity.MembershipGeneration)
            .HasColumnName("membership_generation")
            .HasDefaultValue(0L);

        builder.Property(entity => entity.IsPremium)
            .HasColumnName("is_premium")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(entity => entity.PremiumUntilUtc)
            .HasColumnName("premium_until_utc");

        builder.Property(entity => entity.UpdatedAtUtc)
            .HasColumnName("updated_at_utc")
            .HasDefaultValueSql("now()")
            .IsRequired();
    }
}
