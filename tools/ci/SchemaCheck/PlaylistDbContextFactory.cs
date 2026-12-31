using MelodiasMario.Playlists.Persistence.Database;
using Microsoft.EntityFrameworkCore.Design;

namespace SchemaCheck;

/// <summary>Exposes the PlaylistDbContext model to EF tooling without starting the application.</summary>
public sealed class PlaylistDbContextFactory : IDesignTimeDbContextFactory<PlaylistDbContext>
{
    /// <inheritdoc />
    public PlaylistDbContext CreateDbContext(string[] args)
    {
        return new PlaylistDbContext(ModelOptions.Create<PlaylistDbContext>());
    }
}
