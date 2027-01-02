using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Binds ClosedCommandEntity to the existing playlist_closed_commands schema.</summary>
internal sealed class ClosedCommandConfiguration : IEntityTypeConfiguration<ClosedCommandEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ClosedCommandEntity> builder)
    {
        builder.ToTable("playlist_closed_commands", "public");
        builder.HasKey(row => new { row.GuildId, row.CommandId });

        builder.Property(row => row.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)");

        builder.Property(row => row.CommandId)
            .HasColumnName("command_id");
    }
}
