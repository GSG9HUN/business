using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps PlaylistTrackEntity to the existing playlist schema.</summary>
internal sealed class PlaylistTrackConfiguration : IEntityTypeConfiguration<PlaylistTrackEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<PlaylistTrackEntity> builder)
    {
        builder.ToTable("playlist_tracks");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();
        builder.Property(item => item.PlaylistId)
            .HasColumnName("playlist_id");
        builder.Property(item => item.OrderNumber)
            .HasColumnName("order_number");
        builder.Property(item => item.Source)
            .HasColumnName("source")
            .HasMaxLength(50);
        builder.Property(item => item.TrackIdentifier)
            .HasColumnName("track_identifier")
            .HasMaxLength(1024);
        builder.Property(item => item.TrackUri)
            .HasColumnName("track_uri")
            .HasMaxLength(1024);
        builder.HasIndex(item => new { item.PlaylistId, item.OrderNumber })
            .IsUnique();
        builder.HasOne<PlaylistEntity>()
            .WithMany()
            .HasForeignKey(item => item.PlaylistId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
