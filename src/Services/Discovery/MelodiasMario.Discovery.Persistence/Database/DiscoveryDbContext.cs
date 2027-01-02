using MelodiasMario.Discovery.Persistence.Favorites;
using MelodiasMario.Discovery.Persistence.Search;
using MelodiasMario.PostgreSql;
using Microsoft.EntityFrameworkCore;

namespace MelodiasMario.Discovery.Persistence.Database;

/// <summary>Maps Discovery's existing PostgreSQL tables. Deployment owns migration history and triggers.</summary>
public sealed class DiscoveryDbContext(DbContextOptions<DiscoveryDbContext> options) : DbContext(options)
{
    internal DbSet<FavoriteTrackEntity> FavoriteTracks => Set<FavoriteTrackEntity>();
    internal DbSet<FavoriteRevisionEntity> FavoriteRevisions => Set<FavoriteRevisionEntity>();
    internal DbSet<UserMusicSettingsEntity> UserMusicSettings => Set<UserMusicSettingsEntity>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ConfigurePostgreSql();
        modelBuilder.ApplyConfiguration(new RelationColumnConfiguration());
        modelBuilder.ApplyConfiguration(new RoleMembershipConfiguration());
        modelBuilder.ApplyConfiguration(new DiscoveryStatusConfiguration());
        modelBuilder.ApplyConfiguration(new FavoriteTrackConfiguration());
        modelBuilder.ApplyConfiguration(new FavoriteRevisionConfiguration());
        modelBuilder.ApplyConfiguration(new UserMusicSettingsConfiguration());
    }
}
