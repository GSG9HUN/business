using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Identity.Persistence.Guilds;

/// <summary>Binds GuildListRevisionEntity to the existing guild_list_revisions schema.</summary>
internal sealed class GuildListRevisionConfiguration : IEntityTypeConfiguration<GuildListRevisionEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<GuildListRevisionEntity> builder)
    {
        builder.ToTable("guild_list_revisions", "public");
        builder.HasKey(row => row.UserId);

        builder.Property(row => row.UserId)
            .HasColumnName("user_id")
            .HasColumnType("numeric(20,0)")
            .ValueGeneratedNever();

        builder.Property(row => row.Version)
            .HasColumnName("version");

        builder.Property(row => row.MembershipVersion)
            .HasColumnName("membership_version");
    }
}
