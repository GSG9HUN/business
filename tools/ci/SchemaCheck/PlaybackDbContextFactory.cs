using MelodiasMario.Playback.Persistence.Database;
using Microsoft.EntityFrameworkCore.Design;

namespace SchemaCheck;

/// <summary>Exposes the PlaybackDbContext model to EF tooling without starting the application.</summary>
public sealed class PlaybackDbContextFactory : IDesignTimeDbContextFactory<PlaybackDbContext>
{
    /// <inheritdoc />
    public PlaybackDbContext CreateDbContext(string[] args)
    {
        return new PlaybackDbContext(ModelOptions.Create<PlaybackDbContext>());
    }
}
