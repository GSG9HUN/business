using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Playlists.Persistence.Database;

/// <summary>Maps the independent SQL migration history's data tables. Guild access remains external.</summary>
public sealed class PlaylistDbContext(DbContextOptions<PlaylistDbContext> options) : DbContext(options)
{
    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigurePostgreSql();
        modelBuilder.ApplyConfiguration(new DatabaseTriggerConfiguration());
        modelBuilder.ApplyConfiguration(new SchemaMigrationConfiguration());
        modelBuilder.ApplyConfiguration(new PlaylistConfiguration());
        modelBuilder.ApplyConfiguration(new PlaylistTrackConfiguration());
        modelBuilder.ApplyConfiguration(new SnapshotReceiptConfiguration());
        modelBuilder.ApplyConfiguration(new CommandReceiptConfiguration());
        modelBuilder.ApplyConfiguration(new ClosedCommandConfiguration());
        modelBuilder.ApplyConfiguration(new PlaylistEventHeadConfiguration());
        modelBuilder.ApplyConfiguration(new PlaylistOutboxConfiguration());
    }
}
