using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MelodiasMario.Discovery.Persistence.Favorites;

/// <summary>Binds FavoriteTrackEntity to the existing favorite_track schema.</summary>
internal sealed class FavoriteTrackConfiguration : IEntityTypeConfiguration<FavoriteTrackEntity>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<FavoriteTrackEntity> builder)
    {
        builder.ToTable("favorite_track", "public");
        builder.HasKey(row => row.Id);

        builder.Property(row => row.Id)
            .HasColumnName("id")
            .UseIdentityByDefaultColumn();

        builder.Property(row => row.UserId)
            .HasColumnName("user_id")
            .HasColumnType("numeric(20,0)");

        builder.Property(row => row.TrackKey)
            .HasColumnName("track_key")
            .HasMaxLength(64);

        builder.Property(row => row.TrackIdentifier)
            .HasColumnName("track_identifier");

        builder.Property(row => row.Title)
            .HasColumnName("title");

        builder.Property(row => row.Author)
            .HasColumnName("author");

        builder.Property(row => row.AddedAtUtc)
            .HasColumnName("added_at_utc")
            .HasDefaultValueSql("now()");

        builder.HasIndex(track => new { track.UserId, track.TrackKey })
            .IsUnique();

        builder.HasIndex(track => new { track.UserId, track.Id })
            .HasDatabaseName("favorite_track_user_page");
    }
}
