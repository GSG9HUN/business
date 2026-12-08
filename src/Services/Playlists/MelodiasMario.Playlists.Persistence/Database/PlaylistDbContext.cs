using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps the independent SQL migration history's data tables. Guild access remains external.</summary>
public sealed class PlaylistDbContext(DbContextOptions<PlaylistDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var playlists = modelBuilder.Entity<PlaylistEntity>();
        playlists.ToTable("playlists");
        playlists.HasKey(item => item.Id);
        playlists.Property(item => item.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        playlists.Property(item => item.GuildId).HasColumnName("guild_id").HasConversion<decimal>().HasColumnType("numeric(20,0)");
        playlists.Property(item => item.Name).HasColumnName("name").HasMaxLength(100);
        playlists.Property(item => item.ArtworkUri).HasColumnName("artwork_uri").HasMaxLength(2048);
        playlists.HasIndex(item => new { item.GuildId, item.Name }).IsUnique();

        var tracks = modelBuilder.Entity<PlaylistTrackEntity>();
        tracks.ToTable("playlist_tracks");
        tracks.HasKey(item => item.Id);
        tracks.Property(item => item.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        tracks.Property(item => item.PlaylistId).HasColumnName("playlist_id");
        tracks.Property(item => item.OrderNumber).HasColumnName("order_number");
        tracks.Property(item => item.Source).HasColumnName("source").HasMaxLength(50);
        tracks.Property(item => item.TrackIdentifier).HasColumnName("track_identifier").HasMaxLength(1024);
        tracks.Property(item => item.TrackUri).HasColumnName("track_uri").HasMaxLength(1024);
        tracks.HasIndex(item => new { item.PlaylistId, item.OrderNumber }).IsUnique();
        tracks.HasOne<PlaylistEntity>().WithMany().HasForeignKey(item => item.PlaylistId).OnDelete(DeleteBehavior.Cascade);

        var snapshots = modelBuilder.Entity<SnapshotReceipt>();
        snapshots.ToTable("playlist_snapshot_receipts");
        snapshots.HasKey(item => new { item.GuildId, item.UserId, item.RequestId });
        snapshots.Property(item => item.GuildId).HasColumnName("guild_id").HasConversion<decimal>().HasColumnType("numeric(20,0)");
        snapshots.Property(item => item.UserId).HasColumnName("user_id").HasConversion<decimal>().HasColumnType("numeric(20,0)");
        snapshots.Property(item => item.RequestId).HasColumnName("request_id").HasMaxLength(128);
        snapshots.Property(item => item.Fingerprint).HasColumnName("fingerprint").HasMaxLength(64);
        snapshots.Property(item => item.PlaylistId).HasColumnName("playlist_id");

        var commands = modelBuilder.Entity<CommandReceipt>();
        commands.ToTable("playlist_command_receipts");
        commands.HasKey(item => item.CommandId);
        commands.Property(item => item.CommandId).HasColumnName("command_id");
        commands.Property(item => item.GuildId).HasColumnName("guild_id").HasConversion<decimal>().HasColumnType("numeric(20,0)");
        commands.Property(item => item.CommandType).HasColumnName("command_type");
        commands.Property(item => item.SavedCount).HasColumnName("saved_count");
    }
}
