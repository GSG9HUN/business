using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps PlaylistEntity to the existing playlist schema.</summary>
internal sealed class PlaylistConfiguration : IEntityTypeConfiguration<PlaylistEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlaylistEntity> builder)
    {
        builder.ToTable("playlists");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();
        builder.Property(item => item.GuildId)
            .HasColumnName("guild_id")
            .HasConversion<decimal>()
            .HasColumnType("numeric(20,0)");
        builder.Property(item => item.Name)
            .HasColumnName("name")
            .HasMaxLength(100);
        builder.Property(item => item.ArtworkUri)
            .HasColumnName("artwork_uri")
            .HasMaxLength(2048);
        builder.HasIndex(item => new { item.GuildId, item.Name })
            .IsUnique();
    }
}
